namespace Mailbox.ViewModels;

public sealed class LogIndexModel
{
    public int Page { get; set; }
    public int DeliveryPage { get; set; }
    public int NotificationPage { get; set; }
    public int EventPage { get; set; }
    public int TotalMessages { get; set; }
    public int TotalDeliveries { get; set; }
    public int TotalNotifications { get; set; }
    public int TotalEvents { get; set; }
    public string Sort { get; set; } = "newest";
    public string? SenderFilter { get; set; }
    public List<EmailMessage> Messages { get; set; } = [];
    public List<GmailNotification> Notifications { get; set; } = [];
    public List<WebhookDelivery> Deliveries { get; set; } = [];
    public List<SystemEvent> Events { get; set; } = [];
}

