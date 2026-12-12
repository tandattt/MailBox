using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class GmailNotificationConfiguration : IEntityTypeConfiguration<GmailNotification>
{
    public void Configure(EntityTypeBuilder<GmailNotification> e)
    {
        e.ToTable("gmail_notifications");
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.PubSubMessageId).IsUnique();
        e.HasIndex(x => new { x.Status, x.NextAttemptUtc });
        e.Property(x => x.PubSubMessageId).HasMaxLength(200);
        e.Property(x => x.Subscription).HasMaxLength(500);
        e.Property(x => x.HistoryId).HasMaxLength(100);
        e.Property(x => x.Status).HasMaxLength(30);
        e.Property(x => x.RawPayloadJson).HasColumnType("jsonb");
        e.HasOne(x => x.Mailbox).WithMany(x => x.Notifications).HasForeignKey(x => x.MailboxId).OnDelete(DeleteBehavior.Restrict);
    }
}


