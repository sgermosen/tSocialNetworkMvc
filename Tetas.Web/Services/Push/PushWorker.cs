namespace Tetas.Web.Services.Push
{
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;

    public class PushWorker : BackgroundService
    {
        private const int AtOnce = 8;

        private readonly PushQueue _queue;
        private readonly IServiceScopeFactory _scopes;
        private readonly Dictionary<DeviceKind, IPushSender> _senders;
        private readonly ILogger<PushWorker> _logger;

        public PushWorker(PushQueue queue, IServiceScopeFactory scopes, IEnumerable<IPushSender> senders, ILogger<PushWorker> logger)
        {
            _queue = queue;
            _scopes = scopes;
            _senders = senders.ToDictionary(s => s.Kind);
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var notice in _queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await SendAsync(notice, stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "No se pudieron enviar los avisos de {Url}.", notice.Url);
                }
            }
        }

        private async Task SendAsync(PushNotice notice, CancellationToken stoppingToken)
        {
            using var scope = _scopes.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IDevice>();
            var now = DateTime.UtcNow;

            var devices = (await repository.GetUnawareAsync(notice))
                .Where(d => _senders.ContainsKey(d.Kind) && (notice.IsSummary || OfficeHours.IsOpen(d.User, now)));
            var gone = new ConcurrentBag<long>();
            var options = new ParallelOptions { MaxDegreeOfParallelism = AtOnce, CancellationToken = stoppingToken };

            await Parallel.ForEachAsync(devices, options, async (device, token) =>
            {
                if (!await DeliverAsync(device, notice, token))
                {
                    gone.Add(device.Id);
                }
            });

            await repository.RemoveAsync(gone);
        }

        private async Task<bool> DeliverAsync(Device device, PushNotice notice, CancellationToken token)
        {
            try
            {
                return await _senders[device.Kind].SendAsync(device, notice, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                _logger.LogWarning("Un aviso no llegó a su dispositivo ({Kind}): {Reason}", device.Kind, ex.Message);
                return true;
            }
        }
    }
}
