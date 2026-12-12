using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailMessage
{
    public string? Id { get; set; }
    public string? ThreadId { get; set; }
    public string? HistoryId { get; set; }
    public string? Snippet { get; set; }
    public string? InternalDate { get; set; }
    public List<string>? LabelIds { get; set; }
    public GmailPart? Payload { get; set; }
}

