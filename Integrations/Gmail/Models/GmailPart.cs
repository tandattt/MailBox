using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailPart
{
    public string? MimeType { get; set; }
    public List<GmailHeader>? Headers { get; set; }
    public GmailBody? Body { get; set; }
    public List<GmailPart>? Parts { get; set; }
}

