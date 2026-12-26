namespace Tetas.Web
{
    using Config;
    using Data;
    using Domain.Entities;
    using Helpers;
    using Infraestructure;
    using Infraestructure.Data;
    using Microsoft.AspNetCore.Authentication.JwtBearer;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.DataProtection;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Http.Features;
    using Microsoft.AspNetCore.HttpOverrides;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Localization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.ResponseCompression;
    using Microsoft.AspNetCore.StaticFiles;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Diagnostics;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.IdentityModel.Tokens;
    using System;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Security.Claims;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;

    public class Program
    {
        public const string SqliteMigrations = "Tetas.Migrations.Sqlite";
        public const string AnySession = "AnySession";
        private const string ApiClients = "ApiClients";

        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            ConfigureServices(builder);

            var app = builder.Build();

            ConfigurePipeline(app);

            await RunSeedingAsync(app);

            if (await ConsoleTasks.RunAsync(app, args))
            {
                return;
            }

            await app.RunAsync();
        }

        private static void ConfigureServices(WebApplicationBuilder builder)
        {
            var services = builder.Services;
            var configuration = builder.Configuration;
            var environment = builder.Environment;

            services.AddMyDependencies(configuration);

            var uploadLimit = (configuration.GetValue("Storage:MaxTotalMegabytes", 60) + 1) * 1024L * 1024L;
            builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = uploadLimit);
            services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = uploadLimit);

            services.AddDbContext<ApplicationDbContext>(cfg =>
            {
                var provider = configuration["DatabaseProvider"] ?? "Sqlite";
                if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
                {
                    cfg.UseSqlServer(configuration.GetConnectionString("sGDatabaseCnn"));
                }
                else
                {
                    cfg.UseSqlite(SqliteConnectionString(configuration, environment.ContentRootPath),
                        sqlite => sqlite.MigrationsAssembly(SqliteMigrations));
                }

                cfg.ConfigureWarnings(w => w.Ignore(
                    CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
            });

            services.AddIdentity<ApplicationUser, IdentityRole>(cfg =>
                {
                    cfg.Tokens.AuthenticatorTokenProvider = TokenOptions.DefaultAuthenticatorProvider;
                    cfg.SignIn.RequireConfirmedEmail = false;
                    cfg.User.RequireUniqueEmail = true;
                    cfg.Password.RequireDigit = true;
                    cfg.Password.RequiredUniqueChars = 4;
                    cfg.Password.RequireLowercase = false;
                    cfg.Password.RequireNonAlphanumeric = false;
                    cfg.Password.RequireUppercase = false;
                    cfg.Password.RequiredLength = 8;
                    cfg.Lockout.MaxFailedAccessAttempts = 5;
                    cfg.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                })
                .AddErrorDescriber<SpanishIdentityErrors>()
                .AddPasswordValidator<CommonPasswordValidator>()
                .AddDefaultTokenProviders()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.Configure<DataProtectionTokenProviderOptions>(cfg => cfg.TokenLifespan = TimeSpan.FromHours(3));
            services.Configure<SecurityStampValidatorOptions>(cfg => cfg.ValidationInterval = TimeSpan.FromMinutes(1));

            var keys = configuration["DataProtection:Path"];
            services.AddDataProtection()
                .SetApplicationName("Tetas")
                .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(environment.ContentRootPath,
                    string.IsNullOrWhiteSpace(keys) ? "App_Data/llaves" : keys)));

            EnsureSigningKey(configuration, environment);
            EnsurePublicUrl(configuration, environment);

            services.AddAuthentication()
                .AddPolicyScheme(AnySession, null, cfg => cfg.ForwardDefaultSelector = SelectSession)
                .AddJwtBearer(cfg =>
                {
                    cfg.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = TimeSpan.FromMinutes(1),
                        ValidIssuer = configuration["Tokens:Issuer"],
                        ValidAudience = configuration["Tokens:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(configuration["Tokens:Key"]))
                    };
                    cfg.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = ReadHubToken,
                        OnTokenValidated = CheckSecurityStampAsync
                    };
                });

            services.Configure<CookiePolicyOptions>(options =>
            {
                options.MinimumSameSitePolicy = SameSiteMode.Lax;
            });

            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/entrar";
                options.LogoutPath = "/salir";
                options.AccessDeniedPath = "/error/403";
                options.ReturnUrlParameter = "returnUrl";
                options.Cookie.Name = "tetas.sesion";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(30);
                options.SlidingExpiration = true;
            });

            services.AddAntiforgery(options =>
            {
                options.Cookie.Name = "tetas.form";
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.HeaderName = "X-CSRF-TOKEN";
            });

            services.AddControllersWithViews(options =>
                {
                    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
                    SpanishBindingMessages.Apply(options.ModelBindingMessageProvider);
                })
                .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions))
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(new
                    {
                        message = context.ModelState.Where(e => !e.Key.StartsWith('$')).SelectMany(e => e.Value.Errors)
                            .Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrEmpty(m)) ?? "Revisa los datos."
                    });
                });

            services.AddSignalR().AddJsonProtocol(options => ConfigureJson(options.PayloadSerializerOptions));

            services.AddRouting(options => options.LowercaseUrls = true);

            services.AddRequestLimits(configuration);

            services.AddHealthChecks().AddCheck<DatabaseCheck>("base de datos");

            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.MimeTypes = new[] { "text/css", "text/javascript", "image/svg+xml", "application/manifest+json" };
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
            });

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                if (configuration.GetValue("ReverseProxy:Trusted", false))
                {
                    options.KnownIPNetworks.Clear();
                    options.KnownProxies.Clear();
                }
            });

            services.AddCors(options =>
            {
                var origins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
                options.AddPolicy(ApiClients, policy =>
                {
                    policy.SetIsOriginAllowed(origin => origins.Contains(origin)
                                                        || (environment.IsDevelopment() && new Uri(origin).IsLoopback))
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });
        }

        private static void ConfigurePipeline(WebApplication app)
        {
            var culture = new CultureInfo(app.Configuration["Brand:Culture"] ?? "es-DO");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;

            app.UseForwardedHeaders();
            app.UseHeadRequests();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/error/500");
                app.UseHsts();
            }

            app.Use(async (context, next) =>
            {
                var host = context.Request.Host.Value;
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["X-Frame-Options"] = "DENY";
                context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                context.Response.Headers["Content-Security-Policy"] =
                    "default-src 'self'; img-src 'self' data: blob:; media-src 'self' blob:; object-src 'none'; "
                    + $"connect-src 'self' ws://{host} wss://{host}; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
                await next();
            });

            app.UseWhen(
                context => !context.Request.Path.StartsWithSegments("/api"),
                branch => branch.UseStatusCodePagesWithReExecute("/error/{0}"));
            app.UseHttpsRedirection();
            app.UseResponseCompression();
            app.UseStaticFiles(StaticFiles());
            app.UseRequestLocalization(new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture(culture),
                SupportedCultures = new[] { culture },
                SupportedUICultures = new[] { culture }
            });
            app.UseRouting();
            app.UseCors(ApiClients);
            app.UseCookiePolicy();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseRateLimiter();

            app.MapControllers();

            app.MapHub<Hubs.AppHub>("/hub");

            app.MapHealthChecks("/salud");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
        }

        private static StaticFileOptions StaticFiles()
        {
            var types = new FileExtensionContentTypeProvider();
            types.Mappings[".webmanifest"] = "application/manifest+json";

            return new StaticFileOptions
            {
                ContentTypeProvider = types,
                OnPrepareResponse = context =>
                {
                    var versioned = context.Context.Request.Query.ContainsKey("v")
                                    || context.File.Name.EndsWith(".woff2");
                    context.Context.Response.Headers.CacheControl = versioned
                        ? "public, max-age=31536000, immutable"
                        : "public, max-age=0, must-revalidate";
                }
            };
        }

        private static void ConfigureJson(JsonSerializerOptions options)
        {
            options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        }

        private static string SelectSession(HttpContext context)
        {
            var token = context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        || (context.Request.Path.StartsWithSegments("/hub") && context.Request.Query.ContainsKey("access_token"));
            return token ? JwtBearerDefaults.AuthenticationScheme : IdentityConstants.ApplicationScheme;
        }

        private static Task ReadHubToken(MessageReceivedContext context)
        {
            var token = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hub"))
            {
                context.Token = token;
            }

            return Task.CompletedTask;
        }

        private static async Task CheckSecurityStampAsync(TokenValidatedContext context)
        {
            var helper = context.HttpContext.RequestServices.GetRequiredService<IUserHelper>();
            var user = await helper.GetUserByIdAsync(context.Principal.FindFirstValue(ClaimTypes.NameIdentifier));
            if (user == null || user.Closed || user.SecurityStamp != context.Principal.FindFirstValue(TokenHelper.StampClaim))
            {
                context.Fail("La sesión ya no es válida.");
            }
        }

        private static string SqliteConnectionString(IConfiguration configuration, string root)
        {
            var text = configuration.GetConnectionString("SqliteCnn");
            var cnn = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(
                string.IsNullOrWhiteSpace(text) ? "Data Source=App_Data/tetas.db" : text);

            if (cnn.Mode != Microsoft.Data.Sqlite.SqliteOpenMode.Memory && cnn.DataSource != ":memory:")
            {
                cnn.DataSource = Path.GetFullPath(Path.Combine(root, cnn.DataSource));
                Directory.CreateDirectory(Path.GetDirectoryName(cnn.DataSource));
            }

            return cnn.ToString();
        }

        private static void EnsureSigningKey(IConfiguration configuration, IHostEnvironment environment)
        {
            var configuredKey = configuration["Tokens:Key"];
            if (!string.IsNullOrWhiteSpace(configuredKey))
            {
                if (Encoding.UTF8.GetByteCount(configuredKey) < 32)
                {
                    throw new InvalidOperationException("Tokens:Key must have at least 32 characters.");
                }

                return;
            }

            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "A signing key must be provided in configuration (Tokens:Key) for non-development environments.");
            }

            var path = Path.Combine(environment.ContentRootPath, "App_Data", "token.key");
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
            }

            configuration["Tokens:Key"] = File.ReadAllText(path);
        }

        private static void EnsurePublicUrl(IConfiguration configuration, IHostEnvironment environment)
        {
            var url = configuration["Brand:UrlBase"];
            if (string.IsNullOrWhiteSpace(url) && environment.IsDevelopment())
            {
                return;
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out var address)
                || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
            {
                throw new InvalidOperationException(
                    "The public address of the site must be provided in configuration (Brand:UrlBase), for example https://example.com.");
            }
        }

        private static async Task RunSeedingAsync(WebApplication app)
        {
            using (var scope = app.Services.CreateScope())
            {
                var seeder = scope.ServiceProvider.GetRequiredService<SeedDb>();
                await seeder.SeedAsync();
            }
        }
    }
}
