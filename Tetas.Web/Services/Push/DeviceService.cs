namespace Tetas.Web.Services.Push
{
    using Microsoft.AspNetCore.WebUtilities;
    using Microsoft.Extensions.Configuration;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;

    public class DeviceService
    {
        private const int KeyLength = 65;
        private const int SecretLength = 16;

        private readonly IDevice _devices;
        private readonly string[] _hosts;

        public DeviceService(IDevice devices, IEnumerable<IPushSender> senders, IConfiguration configuration)
        {
            _devices = devices;
            _hosts = configuration.GetSection("Push:Hosts").Get<string[]>() ?? Array.Empty<string>();
            PhonesEnabled = senders.Any(s => s.Kind == DeviceKind.Phone);
        }

        public bool PhonesEnabled { get; }

        public async Task<Result> AddBrowserAsync(BrowserForm form, string userId)
        {
            if (!IsPushService(form.Endpoint) || Size(form.PublicKey) != KeyLength || Size(form.Secret) != SecretLength)
            {
                return Result.Invalid("Este navegador no puede recibir avisos.");
            }

            await _devices.SaveAsync(userId, DeviceKind.Browser, form.Endpoint, form.PublicKey, form.Secret);
            return Result.Ok();
        }

        public async Task AddPhoneAsync(PhoneForm form, string userId)
        {
            await _devices.SaveAsync(userId, DeviceKind.Phone, form.InstallationId);
        }

        public async Task RemoveAsync(string address, string userId)
        {
            await _devices.RemoveAsync(userId, address ?? string.Empty);
        }

        private bool IsPushService(string endpoint)
        {
            return Uri.TryCreate(endpoint, UriKind.Absolute, out var address)
                   && address.Scheme == Uri.UriSchemeHttps
                   && address.IsDefaultPort
                   && address.UserInfo.Length == 0
                   && _hosts.Any(host => host.StartsWith("*.")
                       ? address.Host.EndsWith(host.Substring(1), StringComparison.OrdinalIgnoreCase)
                       : address.Host.Equals(host, StringComparison.OrdinalIgnoreCase));
        }

        private static int Size(string key)
        {
            try
            {
                return WebEncoders.Base64UrlDecode(key).Length;
            }
            catch (FormatException)
            {
                return 0;
            }
        }
    }
}
