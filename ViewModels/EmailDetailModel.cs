namespace Mailbox.ViewModels;

public sealed class EmailDetailModel
{
    public required EmailMessage Email { get; init; }
    public List<WebhookDelivery> Deliveries { get; init; } = [];
    public int TotalDeliveries { get; init; }
    public int Page { get; init; }
    public string Sort { get; init; } = "newest";
}
