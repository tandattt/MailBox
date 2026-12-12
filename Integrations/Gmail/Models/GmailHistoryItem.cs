using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailHistoryItem { public List<GmailAdded>? MessagesAdded { get; set; } }

