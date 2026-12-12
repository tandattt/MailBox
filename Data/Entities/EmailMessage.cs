namespace Mailbox.Data.Entities;

public sealed class EmailMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MailboxId { get; set; }
    public GmailMailbox Mailbox { get; set; } = null!;
    public string GmailMessageId { get; set; } = "";
    public string? GmailThreadId { get; set; }
    public string? GmailHistoryId { get; set; }
    public string FromHeader { get; set; } = "";
    public string? FromAddress { get; set; }
    public string ToHeader { get; set; } = "";
    public string Subject { get; set; } = "";
    public string? Snippet { get; set; }
    public string? BodyText { get; set; }
    public string? BodyHtml { get; set; }
    public string HeadersJson { get; set; } = "{}";
    public string LabelsJson { get; set; } = "[]";
    public string RawGmailJson { get; set; } = "{}";
    public DateTimeOffset ReceivedAtUtc { get; set; }
    public DateTimeOffset LoggedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public int MatchedRuleCount { get; set; }
    public List<WebhookDelivery> Deliveries { get; set; } = [];
}

