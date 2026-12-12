namespace Mailbox.Data.Entities;

public sealed class GmailMailbox
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Address { get; set; } = "";
    public string? HistoryId { get; set; }
    public DateTimeOffset? WatchExpiresUtc { get; set; }
    public DateTimeOffset? LastSyncAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<GmailNotification> Notifications { get; set; } = [];
    public List<EmailMessage> Messages { get; set; } = [];
}

