namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class QuizQuestionConfig : IEntityTypeConfiguration<QuizQuestion>
    {
        public void Configure(EntityTypeBuilder<QuizQuestion> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Text).IsRequired().HasMaxLength(500);
            builder.Property(x => x.Explanation).HasMaxLength(500);
            builder.HasOne(x => x.Quiz).WithMany(q => q.Questions).HasForeignKey(x => x.QuizId);
        }
    }
}
