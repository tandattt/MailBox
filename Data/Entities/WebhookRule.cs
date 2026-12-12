namespace Mailbox.Data.Entities;

public sealed class WebhookRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SenderEmail { get; set; } = "";
    public string WebhookUrl { get; set; } = "";
    public string SigningSecret { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<WebhookDelivery> Deliveries { get; set; } = [];
}

