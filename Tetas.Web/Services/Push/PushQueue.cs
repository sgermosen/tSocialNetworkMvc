namespace Tetas.Web.Services.Push
{
    using Microsoft.Extensions.Configuration;
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public class PushQueue
    {
        private const int Capacity = 2000;

        private readonly Channel<PushNotice> _notices = Channel.CreateBounded<PushNotice>(
            new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.DropOldest });
        private readonly TimeSpan _delay;

        public PushQueue(IConfiguration configuration)
        {
            _delay = TimeSpan.FromSeconds(configuration.GetValue("Push:DelaySeconds", 5));
        }

        public void Add(PushNotice notice)
        {
            if (notice.UserIds.Count > 0)
            {
                _ = AddLaterAsync(notice);
            }
        }

        public IAsyncEnumerable<PushNotice> ReadAllAsync(CancellationToken token)
        {
            return _notices.Reader.ReadAllAsync(token);
        }

        private async Task AddLaterAsync(PushNotice notice)
        {
            await Task.Delay(_delay);
            _notices.Writer.TryWrite(notice);
        }
    }
}
