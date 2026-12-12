namespace Mailbox.Data.Entities;

public sealed class WebhookAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeliveryId { get; set; }
    public WebhookDelivery Delivery { get; set; } = null!;
    public int Number { get; set; }
    public string RequestUrl { get; set; } = "";
    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CompletedAtUtc { get; set; }
    public long DurationMs { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? ResponseHeadersJson { get; set; }
    public string? ResponseBodySnippet { get; set; }
    public string? ErrorType { get; set; }
    public string? ErrorMessage { get; set; }
    public string RequestBodySha256 { get; set; } = "";
    public long RequestTimestamp { get; set; }
}

