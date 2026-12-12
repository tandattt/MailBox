using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

public sealed class GmailEmail
{
    public string Id { get; set; } = "";
    public string? ThreadId { get; set; }
    public string? HistoryId { get; set; }
    public string? Snippet { get; set; }
    public string HeadersJson { get; set; } = "[]";
    public string LabelsJson { get; set; } = "[]";
    public string RawGmailJson { get; set; } = "{}";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string Subject { get; set; } = "";
    public string? BodyText { get; set; }
    public string? BodyHtml { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; }
    public bool IsInbox { get; set; }
}

