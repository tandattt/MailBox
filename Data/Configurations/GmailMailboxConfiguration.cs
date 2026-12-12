using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class GmailMailboxConfiguration : IEntityTypeConfiguration<GmailMailbox>
{
    public void Configure(EntityTypeBuilder<GmailMailbox> e)
    {
        e.ToTable("gmail_mailboxes");
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.Address).IsUnique();
        e.Property(x => x.Address).HasMaxLength(320);
        e.Property(x => x.HistoryId).HasMaxLength(100);
    }
}


