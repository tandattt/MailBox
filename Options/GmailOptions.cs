namespace Mailbox.Options;

public sealed class GmailOptions
{
    public bool Enabled { get; set; }
    public string MailboxAddress { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public string TopicName { get; set; } = "";
    public string AllowedSubscription { get; set; } = "";
    public string VerificationToken { get; set; } = "";

    public bool IsReady => Enabled &&
        !string.IsNullOrWhiteSpace(MailboxAddress) &&
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret) &&
        !string.IsNullOrWhiteSpace(RefreshToken) &&
        !string.IsNullOrWhiteSpace(TopicName) &&
        !string.IsNullOrWhiteSpace(AllowedSubscription) &&
        !string.IsNullOrWhiteSpace(VerificationToken);
}

