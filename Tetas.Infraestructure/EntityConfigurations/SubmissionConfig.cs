namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class SubmissionConfig : IEntityTypeConfiguration<Submission>
    {
        public void Configure(EntityTypeBuilder<Submission> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Body).HasMaxLength(8000);
            builder.Property(x => x.Feedback).HasMaxLength(2000);
            builder.HasIndex(x => new { x.AssignmentId, x.StudentId }).IsUnique();
            builder.HasOne(x => x.Assignment).WithMany(a => a.Submissions).HasForeignKey(x => x.AssignmentId);
            builder.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId);
            builder.HasOne(x => x.GradedBy).WithMany().HasForeignKey(x => x.GradedById);
        }
    }
}
