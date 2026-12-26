namespace Tetas.Web.Helpers
{
    using MailKit.Net.Smtp;
    using MailKit.Security;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;
    using MimeKit;
    using System;
    using System.IO;
    using System.Net;
    using System.Threading.Tasks;

    public class MailHelper : IMailHelper
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<MailHelper> _logger;
        private readonly BrandOptions _brand;

        public MailHelper(IConfiguration configuration, IWebHostEnvironment environment,
            ILogger<MailHelper> logger, IOptions<BrandOptions> brand)
        {
            _configuration = configuration;
            _environment = environment;
            _logger = logger;
            _brand = brand.Value;
        }

        private bool HasServer => !string.IsNullOrWhiteSpace(_configuration["Mail:From"])
                                  && !string.IsNullOrWhiteSpace(_configuration["Mail:Smtp"]);

        public bool CanDeliver => HasServer || _environment.IsDevelopment();

        public async Task<bool> SendMailAsync(string to, string subject, string title, string text, string buttonText, string buttonUrl)
        {
            var html = Render(title, text, buttonText, buttonUrl);

            if (!HasServer)
            {
                if (!_environment.IsDevelopment())
                {
                    _logger.LogError("Falta configurar Mail:From y Mail:Smtp. No se envió el correo «{Subject}».", subject);
                    return false;
                }

                var folder = Path.Combine(_environment.ContentRootPath, "App_Data", "correos");
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.html");
                await File.WriteAllTextAsync(path, html);
                _logger.LogWarning("No hay servidor de correo. El mensaje quedó en {Path}", path);
                return true;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_brand.Name, _configuration["Mail:From"]));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = html, TextBody = $"{title}\n\n{text}\n\n{buttonUrl}" }.ToMessageBody();

            try
            {
                using var client = new SmtpClient();
                await client.ConnectAsync(_configuration["Mail:Smtp"], _configuration.GetValue("Mail:Port", 587), SecureSocketOptions.StartTls);
                if (!string.IsNullOrEmpty(_configuration["Mail:Password"]))
                {
                    var user = _configuration["Mail:User"];
                    await client.AuthenticateAsync(string.IsNullOrEmpty(user) ? _configuration["Mail:From"] : user, _configuration["Mail:Password"]);
                }

                await client.SendAsync(new SmtpSendRequest(message));
                await client.DisconnectAsync(true);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el correo «{Subject}».", subject);
                return false;
            }
        }

        private string Render(string title, string text, string buttonText, string buttonUrl)
        {
            var url = WebUtility.HtmlEncode(buttonUrl);
            return $@"<!doctype html>
<html lang=""es""><body style=""margin:0;padding:32px 16px;background:#f3f6f4;font-family:Arial,Helvetica,sans-serif;color:#17241d"">
<div style=""max-width:480px;margin:0 auto;background:#ffffff;border:1px solid #d9e2dc;border-radius:10px;padding:32px"">
<p style=""margin:0 0 24px;font-weight:bold;color:#1f5a45"">{WebUtility.HtmlEncode(_brand.Name)}</p>
<h1 style=""margin:0 0 12px;font-size:22px"">{WebUtility.HtmlEncode(title)}</h1>
<p style=""margin:0 0 24px;line-height:1.5"">{WebUtility.HtmlEncode(text)}</p>
<p style=""margin:0 0 24px""><a href=""{url}"" style=""display:inline-block;background:#1f5a45;color:#ffffff;padding:12px 20px;border-radius:6px;text-decoration:none;font-weight:bold"">{WebUtility.HtmlEncode(buttonText)}</a></p>
<p style=""margin:0;font-size:13px;color:#5c6f65;line-height:1.5"">Si el botón no funciona, copia este enlace en tu navegador:<br>{url}</p>
</div></body></html>";
        }
    }
}
