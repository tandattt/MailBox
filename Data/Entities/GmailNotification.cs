namespace Mailbox.Data.Entities;

public sealed class GmailNotification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MailboxId { get; set; }
    public GmailMailbox Mailbox { get; set; } = null!;
    public string PubSubMessageId { get; set; } = "";
    public string Subscription { get; set; } = "";
    public string HistoryId { get; set; } = "";
    public string RawPayloadJson { get; set; } = "";
    public int? DeliveryAttempt { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public string Status { get; set; } = "pending";
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset NextAttemptUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAtUtc { get; set; }
}

