namespace Tetas.Infraestructure.EntityConfigurations
{
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class GroupMemberConfig : IEntityTypeConfiguration<GroupMember>
    {
        public void Configure(EntityTypeBuilder<GroupMember> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
            builder.HasIndex(x => new { x.GroupId, x.UserId }).IsUnique();
            builder.HasOne(x => x.Group).WithMany(g => g.GroupMembers).HasForeignKey(x => x.GroupId);
            builder.HasOne(x => x.User).WithMany(u => u.GroupMembers).HasForeignKey(x => x.UserId);
        }
    }
}
