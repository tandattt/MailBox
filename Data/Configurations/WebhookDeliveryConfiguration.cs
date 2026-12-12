using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    public void Configure(EntityTypeBuilder<WebhookDelivery> e)
    {
        e.ToTable("webhook_deliveries");
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.EventId).IsUnique();
        e.HasIndex(x => new { x.Status, x.NextAttemptUtc });
        e.HasIndex(x => new { x.EmailMessageId, x.RuleId }).IsUnique().HasFilter("\"EmailMessageId\" IS NOT NULL AND \"RuleId\" IS NOT NULL");
        e.HasIndex(x => x.CreatedAtUtc);
        e.Property(x => x.EventId).HasMaxLength(100);
        e.Property(x => x.SenderEmail).HasMaxLength(320);
        e.Property(x => x.WebhookUrl).HasMaxLength(2048);
        e.Property(x => x.SigningSecretSnapshot).HasMaxLength(128);
        e.Property(x => x.PayloadJson).HasColumnType("jsonb");
        e.Property(x => x.Status).HasMaxLength(30);
        e.HasOne(x => x.Rule).WithMany(x => x.Deliveries).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.SetNull);
        e.HasOne(x => x.EmailMessage).WithMany(x => x.Deliveries).HasForeignKey(x => x.EmailMessageId).OnDelete(DeleteBehavior.Restrict);
    }
}


