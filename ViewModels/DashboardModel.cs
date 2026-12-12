namespace Mailbox.ViewModels;

public sealed class DashboardModel
{
    public string MailboxAddress { get; set; } = "";
    public string TopicName { get; set; } = "";
    public string AllowedSubscription { get; set; } = "";
    public string VerificationToken { get; set; } = "";
    public bool GmailConfigured { get; set; }
    public GmailMailbox? Mailbox { get; set; }
    public int RuleCount { get; set; }
    public int DeliveredCount { get; set; }
    public int PendingCount { get; set; }
    public string Sort { get; set; } = "newest";
    public int RulePage { get; set; } = 1;
    public int DeliveryPage { get; set; } = 1;
    public int MessagePage { get; set; } = 1;
    public int RuleTotal { get; set; }
    public int DeliveryTotal { get; set; }
    public int MessageTotal { get; set; }
    public List<WebhookRule> Rules { get; set; } = [];
    public List<WebhookDelivery> Deliveries { get; set; } = [];
    public List<EmailMessage> RecentMessages { get; set; } = [];
    public List<GmailNotification> RecentNotifications { get; set; } = [];
}

