namespace Mailbox.Data.Entities;

public sealed class WebhookDelivery
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? RuleId { get; set; }
    public WebhookRule? Rule { get; set; }
    public Guid? EmailMessageId { get; set; }
    public EmailMessage? EmailMessage { get; set; }
    public string EventId { get; set; } = "";
    public string SenderEmail { get; set; } = "";
    // URL lúc tạo delivery; giữ nguyên để lịch sử không bị ghi đè khi rule đổi URL.
    public string WebhookUrl { get; set; } = "";
    public string SigningSecretSnapshot { get; set; } = "";
    public string PayloadJson { get; set; } = "";
    public bool IsTest { get; set; }
    public string Status { get; set; } = "pending";
    public int AttemptCount { get; set; }
    public int AttemptCycleStart { get; set; }
    public int? LastStatusCode { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset NextAttemptUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeliveredAtUtc { get; set; }
    public List<WebhookAttempt> Attempts { get; set; } = [];
}

