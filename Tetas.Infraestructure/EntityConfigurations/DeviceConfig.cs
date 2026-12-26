namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class DeviceConfig : IEntityTypeConfiguration<Device>
    {
        public void Configure(EntityTypeBuilder<Device> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.UserId).IsRequired();
            builder.Property(x => x.Address).IsRequired().HasMaxLength(1000);
            builder.Property(x => x.AddressHash).IsRequired().HasMaxLength(64);
            builder.Property(x => x.PublicKey).HasMaxLength(100);
            builder.Property(x => x.Secret).HasMaxLength(50);
            builder.HasIndex(x => x.AddressHash).IsUnique();
            builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        }
    }
}
