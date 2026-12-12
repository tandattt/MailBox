using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class EmailMessageConfiguration : IEntityTypeConfiguration<EmailMessage>
{
    public void Configure(EntityTypeBuilder<EmailMessage> e)
    {
        e.ToTable("email_messages");
        e.HasKey(x => x.Id);
        e.HasIndex(x => new { x.MailboxId, x.GmailMessageId }).IsUnique();
        e.HasIndex(x => new { x.FromAddress, x.ReceivedAtUtc });
        e.HasIndex(x => x.LoggedAtUtc);
        e.Property(x => x.GmailMessageId).HasMaxLength(200);
        e.Property(x => x.GmailThreadId).HasMaxLength(200);
        e.Property(x => x.GmailHistoryId).HasMaxLength(100);
        e.Property(x => x.FromAddress).HasMaxLength(320);
        e.Property(x => x.HeadersJson).HasColumnType("jsonb");
        e.Property(x => x.LabelsJson).HasColumnType("jsonb");
        e.Property(x => x.RawGmailJson).HasColumnType("jsonb");
        e.HasOne(x => x.Mailbox).WithMany(x => x.Messages).HasForeignKey(x => x.MailboxId).OnDelete(DeleteBehavior.Restrict);
    }
}


