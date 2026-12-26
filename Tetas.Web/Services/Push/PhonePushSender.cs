namespace Tetas.Web.Services.Push
{
    using FirebaseAdmin.Messaging;
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;

    public class PhonePushSender : IPushSender
    {
        private static readonly TimeSpan KeepTrying = TimeSpan.FromDays(1);

        private readonly FirebaseMessaging _messaging;

        public PhonePushSender(FirebaseMessaging messaging)
        {
            _messaging = messaging;
        }

        public DeviceKind Kind => DeviceKind.Phone;

        public async Task<bool> SendAsync(Device device, PushNotice notice, CancellationToken token)
        {
            var message = new Message
            {
                Fid = device.Address,
                Notification = new FirebaseAdmin.Messaging.Notification { Title = notice.Title, Body = notice.Body },
                Data = new Dictionary<string, string> { ["url"] = notice.Url },
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    TimeToLive = KeepTrying,
                    Notification = new AndroidNotification { Tag = notice.Url }
                },
                Apns = new ApnsConfig
                {
                    Headers = new Dictionary<string, string> { ["apns-collapse-id"] = notice.Url },
                    Aps = new Aps { Sound = "default" }
                }
            };

            try
            {
                await _messaging.SendAsync(message, token);
                return true;
            }
            catch (FirebaseMessagingException ex) when (ex.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.SenderIdMismatch)
            {
                return false;
            }
        }
    }
}
