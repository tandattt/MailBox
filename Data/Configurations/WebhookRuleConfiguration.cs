using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class WebhookRuleConfiguration : IEntityTypeConfiguration<WebhookRule>
{
    public void Configure(EntityTypeBuilder<WebhookRule> e)
    {
        e.ToTable("webhook_rules");
        e.HasKey(x => x.Id);
        e.HasIndex(x => new { x.SenderEmail, x.WebhookUrl }).IsUnique();
        e.HasIndex(x => new { x.Enabled, x.SenderEmail });
        e.Property(x => x.SenderEmail).HasMaxLength(320);
        e.Property(x => x.WebhookUrl).HasMaxLength(2048);
        e.Property(x => x.SigningSecret).HasMaxLength(128);
    }
}


