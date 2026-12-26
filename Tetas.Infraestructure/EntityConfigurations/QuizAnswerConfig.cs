namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class QuizAnswerConfig : IEntityTypeConfiguration<QuizAnswer>
    {
        public void Configure(EntityTypeBuilder<QuizAnswer> builder)
        {
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique();
            builder.HasOne(x => x.Attempt).WithMany(a => a.Answers).HasForeignKey(x => x.AttemptId);
            builder.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId);
            builder.HasOne(x => x.Option).WithMany().HasForeignKey(x => x.OptionId);
        }
    }
}
