namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class AssignmentConfig : IEntityTypeConfiguration<Assignment>
    {
        public void Configure(EntityTypeBuilder<Assignment> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
            builder.Property(x => x.Instructions).HasMaxLength(4000);
            builder.HasIndex(x => new { x.GroupId, x.DueAt });
            builder.HasOne(x => x.Group).WithMany(g => g.Assignments).HasForeignKey(x => x.GroupId);
            builder.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId);
        }
    }
}
