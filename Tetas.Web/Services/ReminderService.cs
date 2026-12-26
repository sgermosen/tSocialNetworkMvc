namespace Tetas.Web.Services
{
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;

    public class ReminderService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan Ahead = TimeSpan.FromHours(24);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<ReminderService> _logger;

        public ReminderService(IServiceScopeFactory scopes, ILogger<ReminderService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);
            do
            {
                try
                {
                    await RunOnceAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudieron enviar los recordatorios de tareas.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        public async Task RunOnceAsync()
        {
            using var scope = _scopes.CreateScope();
            var assignments = scope.ServiceProvider.GetRequiredService<IAssignment>();
            var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var now = DateTime.UtcNow;

            foreach (var assignment in await assignments.GetDueSoonAsync(now, now.Add(Ahead)))
            {
                var students = await assignments.GetStudentsWithoutWorkAsync(assignment);
                await notifications.NotifyAsync(students, new Notification
                {
                    Kind = NotificationKind.AssignmentDue,
                    Message = $"Queda menos de un día para entregar «{assignment.Name}» en {assignment.Group.Name}",
                    Url = $"/tareas/{assignment.Id}",
                    GroupId = assignment.GroupId,
                    TargetId = assignment.Id
                });
                await assignments.MarkReminderSentAsync(assignment);
            }
        }
    }
}
