using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailHistoryPage
{
    public string? HistoryId { get; set; }
    public string? NextPageToken { get; set; }
    public List<GmailHistoryItem>? History { get; set; }
}

