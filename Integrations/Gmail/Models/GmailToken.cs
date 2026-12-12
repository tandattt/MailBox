using System.Text.Json.Serialization;

namespace Mailbox.Integrations.Gmail.Models;

internal sealed class GmailToken
{
    [JsonPropertyName("access_token")] public string? AccessToken { get; set; }
    [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
}

