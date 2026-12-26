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
        private const int FirstHour = 8;
        private const int LastHour = 21;

        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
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
                    await RunOnceAsync(DateTime.UtcNow);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudieron enviar los recordatorios.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        public async Task RunOnceAsync(DateTime now)
        {
            using var scope = _scopes.CreateScope();
            var assignments = scope.ServiceProvider.GetRequiredService<IAssignment>();
            var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

            await notifications.CatchUpAsync(now);

            foreach (var assignment in await assignments.GetDueSoonAsync(now, now.Add(Ahead)))
            {
                if (!IsDaytime(assignment.Group.Owner, now))
                {
                    continue;
                }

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

        private static bool IsDaytime(ApplicationUser teacher, DateTime now)
        {
            var hour = TimeZoneInfo.ConvertTimeFromUtc(now, OfficeHours.FindZone(teacher?.TimeZoneId)).Hour;
            return hour >= FirstHour && hour < LastHour;
        }
    }
}
