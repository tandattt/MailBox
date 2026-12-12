using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class AdminUserConfiguration : IEntityTypeConfiguration<AdminUser>
{
    public void Configure(EntityTypeBuilder<AdminUser> e)
    {
        e.ToTable("admin_users");
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.Username).IsUnique();
        e.Property(x => x.Username).HasMaxLength(100);
        e.Property(x => x.PasswordSalt).HasMaxLength(100);
        e.Property(x => x.PasswordHash).HasMaxLength(150);
    }
}


