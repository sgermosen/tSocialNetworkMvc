namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class AttachmentConfig : IEntityTypeConfiguration<Attachment>
    {
        public void Configure(EntityTypeBuilder<Attachment> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Key).IsRequired().HasMaxLength(64);
            builder.Property(x => x.FileName).IsRequired().HasMaxLength(200);
            builder.Property(x => x.ContentType).IsRequired().HasMaxLength(120);
            builder.HasIndex(x => x.Key).IsUnique();
            builder.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId);
            builder.HasOne(x => x.Post).WithMany(p => p.Attachments).HasForeignKey(x => x.PostId);
            builder.HasOne(x => x.Assignment).WithMany(a => a.Attachments).HasForeignKey(x => x.AssignmentId);
            builder.HasOne(x => x.Submission).WithMany(s => s.Attachments).HasForeignKey(x => x.SubmissionId);
            builder.HasOne(x => x.Message).WithMany(m => m.Attachments).HasForeignKey(x => x.MessageId);
        }
    }
}
