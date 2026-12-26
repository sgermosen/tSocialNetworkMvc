using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tetas.Infraestructure.Data;
using Tetas.Repositories.Contracts;
using Tetas.Repositories.Implementations;
using Tetas.Web.Data;
using Tetas.Web.Helpers;
using Tetas.Web.Services;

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
        services.AddSingleton<LiveQuizService>();
        services.AddHostedService<ReminderService>();
        services.AddTransient<SeedDb>();
        services.AddTransient<DemoData>();
        #endregion
    }
}
