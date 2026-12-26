namespace Tetas.Web.Services.Push
{
    using Lib.Net.Http.WebPush;
    using Lib.Net.Http.WebPush.Authentication;
    using Microsoft.Extensions.Options;
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Web.Helpers;

    public class BrowserPushSender : IPushSender
    {
        public const string ClientName = "avisos";
        private static readonly TimeSpan KeepTrying = TimeSpan.FromDays(1);

        private readonly PushServiceClient _client;

        public BrowserPushSender(IHttpClientFactory http, PushKeys keys, IOptions<BrandOptions> brand)
        {
            _client = new PushServiceClient(http.CreateClient(ClientName))
            {
                DefaultAuthentication = new VapidAuthentication(keys.PublicKey, keys.PrivateKey) { Subject = Contact(brand.Value) },
                DefaultAuthenticationScheme = VapidAuthenticationScheme.Vapid,
                AutoRetryAfter = false
            };
        }

        public DeviceKind Kind => DeviceKind.Browser;

        public async Task<bool> SendAsync(Device device, PushNotice notice, CancellationToken token)
        {
            var subscription = new PushSubscription { Endpoint = device.Address };
            subscription.SetKey(PushEncryptionKeyName.P256DH, device.PublicKey);
            subscription.SetKey(PushEncryptionKeyName.Auth, device.Secret);

            var content = JsonSerializer.Serialize(new
            {
                title = notice.Title,
                body = notice.Body,
                url = notice.Url,
                renotify = notice.MessageId.HasValue
            });
            var message = new PushMessage(content)
            {
                TimeToLive = (int)KeepTrying.TotalSeconds,
                Urgency = PushMessageUrgency.High
            };

            try
            {
                await _client.RequestPushMessageDeliveryAsync(subscription, message, token);
                return true;
            }
            catch (PushServiceClientException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                return false;
            }
        }

        private static string Contact(BrandOptions brand)
        {
            if (!string.IsNullOrWhiteSpace(brand.ContactEmail))
            {
                return $"mailto:{brand.ContactEmail}";
            }

            return brand.UrlBase?.StartsWith("https://") == true ? brand.UrlBase : "mailto:avisos@example.com";
        }
    }
}
