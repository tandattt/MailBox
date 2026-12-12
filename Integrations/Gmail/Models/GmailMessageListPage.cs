namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailMessageListPage
{
    public List<GmailReference>? Messages { get; set; }
    public string? NextPageToken { get; set; }
}
