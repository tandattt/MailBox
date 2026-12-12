using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailAdded { public GmailReference? Message { get; set; } }

