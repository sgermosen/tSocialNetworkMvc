namespace Tetas.Web.Config
{
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.RateLimiting;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using System;
    using System.Security.Claims;
    using System.Threading.RateLimiting;
    using System.Threading.Tasks;

    public static class RequestLimits
    {
        public const string Access = "entrada";
        public const string Sensitive = "sensible";
        public const string Codes = "codigos";

        public static void AddRequestLimits(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, _) =>
                {
                    context.HttpContext.Response.Headers.RetryAfter = "60";
                    return ValueTask.CompletedTask;
                };

                options.AddPolicy(Access, context => Window(context, "a", configuration.GetValue("Limits:Access", 120)));
                options.AddPolicy(Sensitive, context => Window(context, "s", configuration.GetValue("Limits:Sensitive", 20)));
                options.AddPolicy(Codes, context => Window(context, "c", configuration.GetValue("Limits:Codes", 120)));
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    Window(context, "g", configuration.GetValue("Limits:General", 1200)));
            });
        }

        private static RateLimitPartition<string> Window(HttpContext context, string prefix, int limit)
        {
            var who = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? context.Connection.RemoteIpAddress?.ToString()
                      ?? "desconocido";

            if (limit <= 0)
            {
                return RateLimitPartition.GetNoLimiter("sin-limite");
            }

            return RateLimitPartition.GetFixedWindowLimiter($"{prefix}:{who}", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
        }
    }
}
