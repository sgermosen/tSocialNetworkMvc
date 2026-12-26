namespace Tetas.Web.Config
{
    using Microsoft.Extensions.Diagnostics.HealthChecks;
    using System.Threading;
    using System.Threading.Tasks;
    using Tetas.Infraestructure;

    public class DatabaseCheck : IHealthCheck
    {
        private readonly ApplicationDbContext _context;

        public DatabaseCheck(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            return await _context.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("No hay conexión con la base de datos.");
        }
    }
}
