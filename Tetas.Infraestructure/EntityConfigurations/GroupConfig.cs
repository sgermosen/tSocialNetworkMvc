namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class GroupConfig : IEntityTypeConfiguration<Group>
    {
        public void Configure(EntityTypeBuilder<Group> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
            builder.Property(x => x.PictureUrl).HasMaxLength(500);
            builder.Property(x => x.Description).HasMaxLength(1000);
            builder.Property(x => x.Section).HasMaxLength(60);
            builder.Property(x => x.Color).IsRequired().HasMaxLength(20);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(12);
            builder.Property(x => x.Link).IsRequired().HasMaxLength(500);
            builder.HasIndex(x => x.Code).IsUnique();
            builder.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId);
        }
    }
}
