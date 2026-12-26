namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class ConversationConfig : IEntityTypeConfiguration<Conversation>
    {
        public void Configure(EntityTypeBuilder<Conversation> builder)
        {
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.FirstUserId, x.SecondUserId }).IsUnique();
            builder.HasOne(x => x.FirstUser).WithMany().HasForeignKey(x => x.FirstUserId);
            builder.HasOne(x => x.SecondUser).WithMany().HasForeignKey(x => x.SecondUserId);
        }
    }
}
