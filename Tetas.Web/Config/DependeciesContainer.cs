using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http;
using System.Threading;
using Tetas.Infraestructure.Data;
using Tetas.Repositories.Contracts;
using Tetas.Repositories.Implementations;
using Tetas.Web.Data;
using Tetas.Web.Helpers;
using Tetas.Web.Services;
using Tetas.Web.Services.Push;

public static class DependeciesContainer
{
    public static void AddMyDependencies(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {

        #region Current User
        //services.AddTransient<IHttpContextAccessor, HttpContextAccessor>();
        services.AddHttpContextAccessor();
        services.AddScoped<IUserClock, UserClock>();
        #endregion

        #region RepositoryScopes

        //services.AddScoped<IPostComment, PostCommentRepository>();
        services.AddScoped<IPost, PostRepository>();
        services.AddScoped<IGroup, GroupRepository>();
        services.AddScoped<IAssignment, AssignmentRepository>();
        services.AddScoped<IQuiz, QuizRepository>();
        services.AddScoped<IChat, ChatRepository>();
        services.AddScoped<INotification, NotificationRepository>();
        services.AddScoped<IAttachment, AttachmentRepository>();
        services.AddScoped<IModeration, ModerationRepository>();
        services.AddScoped<IAccount, AccountRepository>();
        services.AddScoped<IDevice, DeviceRepository>();

        #endregion
        #region My services
        services.Configure<BrandOptions>(configuration.GetSection("Brand"));
        services.AddScoped<IPsSelectList, PsSelectList>();
        services.AddScoped<IUserHelper, UserHelper>();
        services.AddScoped<IMailHelper, MailHelper>();
        services.AddScoped<ITokenHelper, TokenHelper>();
        services.AddSingleton<IFileHelper, FileHelper>();
        services.AddSingleton<ITicketHelper, TicketHelper>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<AccountService>();
        services.AddScoped<ClassService>();
        services.AddScoped<PostService>();
        services.AddScoped<AssignmentService>();
        services.AddScoped<QuizService>();
        services.AddScoped<ChatService>();
        services.AddScoped<ModerationService>();
        services.AddSingleton<WordFilter>();
        services.AddSingleton<LiveQuizService>();
        services.AddHostedService<ReminderService>();
        services.AddTransient<SeedDb>();
        services.AddTransient<DemoData>();
        #endregion
        #region Push notices
        services.AddScoped<DeviceService>();
        services.AddSingleton<PushKeys>();
        services.AddSingleton<PushQueue>();
        services.AddHostedService<PushWorker>();
        services.AddSingleton<IPushSender, BrowserPushSender>();
        services.AddHttpClient(BrowserPushSender.ClientName, http => http.Timeout = TimeSpan.FromSeconds(15))
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            });

        var credentials = configuration["Push:FirebaseCredentials"];
        if (!string.IsNullOrWhiteSpace(credentials))
        {
            services.AddSingleton<IPushSender>(_ => new PhonePushSender(FirebaseMessaging.GetMessaging(FirebaseApp.Create(
                new AppOptions
                {
                    Credential = CredentialFactory.FromFile<ServiceAccountCredential>(credentials).ToGoogleCredential()
                }))));
        }
        #endregion
    }
}
