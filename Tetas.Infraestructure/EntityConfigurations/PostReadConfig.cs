namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class PostReadConfig : IEntityTypeConfiguration<PostRead>
    {
        public void Configure(EntityTypeBuilder<PostRead> builder)
        {
            builder.HasKey(x => new { x.PostId, x.UserId });
            builder.HasOne(x => x.Post).WithMany(p => p.Reads).HasForeignKey(x => x.PostId);
            builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        }
    }
}
