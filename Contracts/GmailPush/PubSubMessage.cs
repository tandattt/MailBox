namespace Mailbox.Contracts.GmailPush;

public sealed class PubSubMessage
{
    public string? MessageId { get; set; }
    public string? Data { get; set; }
    public DateTimeOffset? PublishTime { get; set; }
}

