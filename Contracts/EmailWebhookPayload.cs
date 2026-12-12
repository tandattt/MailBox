namespace Mailbox.Contracts;

public sealed class EmailWebhookPayload
{
    public string EventId { get; set; } = "";
    public string MessageId { get; set; } = "";
    public string Mailbox { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string Subject { get; set; } = "";
    public string? BodyText { get; set; }
    public string? BodyHtml { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; }
    public bool IsTest { get; set; }
}

