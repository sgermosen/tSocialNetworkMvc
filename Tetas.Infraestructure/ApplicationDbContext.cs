using Tetas.Infraestructure.Data;

namespace Tetas.Infraestructure
{
    using Domain.Entities;
    using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore;
    using System;
    using System.Linq;

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ...

            base.OnModelCreating(modelBuilder);

            AddMyFilters(ref modelBuilder);

            // modelBuilder.ApplyAllConfigurations(); 
            //registering the configurations for all the classes

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            //  new ApplicationUserConfig(modelBuilder.Entity<ApplicationUser>());
            //new OwnerConfig(modelBuilder.Entity<Owner>());
            //new ShopConfig(modelBuilder.Entity<Shop>());

            var cascadeFKs = modelBuilder.Model.GetEntityTypes()
                .SelectMany(t => t.GetForeignKeys())
                .Where(fk => !fk.IsOwnership && fk.DeleteBehavior == DeleteBehavior.Cascade);

            foreach (var fk in cascadeFKs)
                fk.DeleteBehavior = DeleteBehavior.Restrict;

            ////if I want to remove the AspNet prefix from the identity tables
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                var table = entityType.GetTableName();
                if (table != null && table.StartsWith("AspNet"))
                {
                    entityType.SetTableName(table.Substring(6));
                }
            };
          
        }

        private void AddMyFilters(ref ModelBuilder modelBuilder)
        {
             
            #region SoftDeleted
            modelBuilder.Entity<PostComment>().HasQueryFilter(x => !x.Deleted);
            modelBuilder.Entity<Post>().HasQueryFilter(x => !x.Deleted);         
            modelBuilder.Entity<Group>().HasQueryFilter(x => !x.Deleted);
            modelBuilder.Entity<GroupMember>().HasQueryFilter(x => !x.Deleted);
            modelBuilder.Entity<GroupType>().HasQueryFilter(x => !x.Deleted);
            modelBuilder.Entity<Privacy>().HasQueryFilter(x => !x.Deleted);
            modelBuilder.Entity<Assignment>().HasQueryFilter(x => !x.Deleted);
            modelBuilder.Entity<Quiz>().HasQueryFilter(x => !x.Deleted);
            #endregion
        }

        //public DbSet<Owner> Owners { get; set; }

        public DbSet<Post> Posts { get; set; }

        public DbSet<PostComment> PostComments { get; set; }

        public DbSet<PostRead> PostReads { get; set; }

        public DbSet<Reaction> Reactions { get; set; }

        public DbSet<Group> Groups { get; set; }

        public DbSet<GroupMember> GroupMembers { get; set; }

        public DbSet<GroupType> GroupTypes { get; set; }

        public DbSet<Privacy> Privacies { get; set; }

        public DbSet<Assignment> Assignments { get; set; }

        public DbSet<Submission> Submissions { get; set; }

        public DbSet<Attachment> Attachments { get; set; }

        public DbSet<Quiz> Quizzes { get; set; }

        public DbSet<QuizQuestion> QuizQuestions { get; set; }

        public DbSet<QuizOption> QuizOptions { get; set; }

        public DbSet<QuizAttempt> QuizAttempts { get; set; }

        public DbSet<QuizAnswer> QuizAnswers { get; set; }

        public DbSet<Conversation> Conversations { get; set; }

        public DbSet<ChatMessage> ChatMessages { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<UserBlock> UserBlocks { get; set; }

        public DbSet<Report> Reports { get; set; }

        public DbSet<RefreshToken> RefreshTokens { get; set; }

        public DbSet<Device> Devices { get; set; }

    }
}
