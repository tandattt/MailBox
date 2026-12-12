using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailHeader { public string? Name { get; set; } public string? Value { get; set; } }

