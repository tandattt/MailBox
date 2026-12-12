namespace Mailbox.ViewModels;

public sealed class DeliveryDetailModel
{
    public required WebhookDelivery Delivery { get; init; }
    public List<WebhookAttempt> Attempts { get; init; } = [];
    public int TotalAttempts { get; init; }
    public int Page { get; init; }
    public string Sort { get; init; } = "newest";
}
