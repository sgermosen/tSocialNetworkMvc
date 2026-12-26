namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class ReportConfig : IEntityTypeConfiguration<Report>
    {
        public void Configure(EntityTypeBuilder<Report> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.TargetId).IsRequired().HasMaxLength(64);
            builder.Property(x => x.Snapshot).HasMaxLength(1000);
            builder.Property(x => x.Reason).HasMaxLength(500);
            builder.HasIndex(x => x.Status);
            builder.HasOne(x => x.Reporter).WithMany().HasForeignKey(x => x.ReporterId);
            builder.HasOne(x => x.ReportedUser).WithMany().HasForeignKey(x => x.ReportedUserId);
            builder.HasOne(x => x.ResolvedBy).WithMany().HasForeignKey(x => x.ResolvedById);
        }
    }
}
