using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class WebhookAttemptConfiguration : IEntityTypeConfiguration<WebhookAttempt>
{
    public void Configure(EntityTypeBuilder<WebhookAttempt> e)
    {
        e.ToTable("webhook_attempts");
        e.HasKey(x => x.Id);
        e.HasIndex(x => new { x.DeliveryId, x.Number }).IsUnique();
        e.HasIndex(x => x.StartedAtUtc);
        e.Property(x => x.RequestBodySha256).HasMaxLength(64);
        e.Property(x => x.RequestUrl).HasMaxLength(2048);
        e.Property(x => x.ResponseHeadersJson).HasColumnType("jsonb");
        e.Property(x => x.ErrorType).HasMaxLength(100);
        e.Property(x => x.ResponseBodySnippet).HasMaxLength(2000);
        e.Property(x => x.ErrorMessage).HasMaxLength(2000);
        e.HasOne(x => x.Delivery).WithMany(x => x.Attempts).HasForeignKey(x => x.DeliveryId).OnDelete(DeleteBehavior.Cascade);
    }
}


