namespace Mailbox.Contracts.GmailPush;

public sealed class PubSubEnvelope
{
    public string? Subscription { get; set; }
    public PubSubMessage? Message { get; set; }
    public int? DeliveryAttempt { get; set; }
}

