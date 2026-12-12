using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailWatch { public string? HistoryId { get; set; } public string? Expiration { get; set; } }

