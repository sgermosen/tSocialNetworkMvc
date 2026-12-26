namespace Tetas.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using System.IO;
    using System.Security.Claims;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;

    [Authorize(AuthenticationSchemes = Program.AnySession)]
    public class FilesController : Controller
    {
        private readonly IAttachment _attachments;
        private readonly IFileHelper _files;
        private readonly ITicketHelper _tickets;

        public FilesController(IAttachment attachments, IFileHelper files, ITicketHelper tickets)
        {
            _attachments = attachments;
            _files = files;
            _tickets = tickets;
        }

        [HttpGet("/archivos/{key}/{name}")]
        public async Task<IActionResult> Download(string key, string name, bool descargar)
        {
            var file = await _attachments.GetReadableAsync(key, User.FindFirstValue(ClaimTypes.NameIdentifier));
            if (file == null && User.IsInRole(ConsoleTasks.AdminRole))
            {
                file = await _attachments.GetReportedAsync(key);
            }

            var stream = file == null ? null : _files.Open(file.Key);
            if (stream == null)
            {
                return NotFound();
            }

            return Send(file, stream, descargar);
        }

        [AllowAnonymous]
        [HttpGet("/descargas/{ticket}/{name}")]
        public async Task<IActionResult> DownloadWithTicket(string ticket, string name)
        {
            var (key, userId) = _tickets.Read(ticket);
            var file = key == null ? null : await _attachments.GetReadableAsync(key, userId);
            var stream = file == null ? null : _files.Open(file.Key);
            return stream == null ? NotFound() : Send(file, stream, false);
        }

        private IActionResult Send(Attachment file, Stream stream, bool download)
        {
            Response.Headers.CacheControl = "private, max-age=86400";
            Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; sandbox";

            var inline = !download && (file.ContentType.StartsWith("image/") || file.ContentType.StartsWith("audio/")
                                                                              || file.ContentType.StartsWith("video/")
                                                                              || file.ContentType == "application/pdf");
            if (inline)
            {
                if (file.ContentType == "application/pdf")
                {
                    Response.Headers["Content-Security-Policy"] = "default-src 'self'; style-src 'unsafe-inline'; object-src 'self'";
                }

                return File(stream, file.ContentType, true);
            }

            return File(stream, file.ContentType, file.FileName, true);
        }

        [HttpGet("/fotos/{key}")]
        public IActionResult Picture(string key)
        {
            var stream = key.StartsWith(FileHelper.PicturePrefix) ? _files.Open(key) : null;
            if (stream == null)
            {
                return NotFound();
            }

            Response.Headers.CacheControl = "private, max-age=604800, immutable";
            return File(stream, "image/jpeg");
        }
    }
}
