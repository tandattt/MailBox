using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Mailbox.Integrations.Gmail.Models;
using Microsoft.Extensions.Options;

namespace Mailbox.Integrations.Gmail;

public sealed class GmailClient(HttpClient http, IOptions<GmailOptions> options)
{
    private readonly GmailOptions _config = options.Value;
    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _tokenExpiresUtc;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<(string HistoryId, DateTimeOffset? ExpiresUtc)> WatchAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "users/me/watch")
        {
            Content = JsonContent.Create(new
            {
                topicName = _config.TopicName,
                labelIds = new[] { "INBOX" },
                labelFilterBehavior = "INCLUDE"
            })
        };
        var watch = await SendAsync<GmailWatch>(request, ct);
        if (string.IsNullOrWhiteSpace(watch.HistoryId)) throw new InvalidOperationException("Gmail watch không trả historyId.");
        DateTimeOffset? expires = long.TryParse(watch.Expiration, out var ms)
            ? DateTimeOffset.FromUnixTimeMilliseconds(ms) : null;
        return (watch.HistoryId, expires);
    }

    public async Task<(IReadOnlyList<string> MessageIds, string? LatestHistoryId)> HistoryAsync(string fromHistoryId, CancellationToken ct)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        string? pageToken = null;
        string? latestHistoryId = null;
        do
        {
            var url = $"users/me/history?startHistoryId={Uri.EscapeDataString(fromHistoryId)}&historyTypes=messageAdded&maxResults=500";
            if (pageToken is not null) url += "&pageToken=" + Uri.EscapeDataString(pageToken);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            var result = await SendAsync<GmailHistoryPage>(request, ct);
            latestHistoryId = result.HistoryId ?? latestHistoryId;
            foreach (var item in result.History ?? [])
                foreach (var added in item.MessagesAdded ?? [])
                    if (!string.IsNullOrWhiteSpace(added.Message?.Id)) ids.Add(added.Message.Id);
            pageToken = result.NextPageToken;
        } while (!string.IsNullOrWhiteSpace(pageToken));
        return (ids.ToList(), latestHistoryId);
    }

    public async Task<IReadOnlyList<string>> ListInboxMessageIdsSinceAsync(DateTimeOffset? lastSyncAtUtc, CancellationToken ct)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var query = lastSyncAtUtc is null ? null :
            "after:" + lastSyncAtUtc.Value.AddDays(-1).UtcDateTime.ToString("yyyy/MM/dd");
        string? pageToken = null;
        do
        {
            var url = "users/me/messages?labelIds=INBOX&maxResults=500";
            if (query is not null) url += "&q=" + Uri.EscapeDataString(query);
            if (pageToken is not null) url += "&pageToken=" + Uri.EscapeDataString(pageToken);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            var result = await SendAsync<GmailMessageListPage>(request, ct);
            foreach (var message in result.Messages ?? [])
                if (!string.IsNullOrWhiteSpace(message.Id)) ids.Add(message.Id);
            pageToken = result.NextPageToken;
        } while (!string.IsNullOrWhiteSpace(pageToken));
        return ids.ToList();
    }

    public async Task<GmailEmail> MessageAsync(string id, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"users/me/messages/{Uri.EscapeDataString(id)}?format=full");
        var message = await SendAsync<GmailMessage>(request, ct);
        var headers = message.Payload?.Headers ?? [];
        string Header(string name) => headers.FirstOrDefault(h => string.Equals(h.Name, name, StringComparison.OrdinalIgnoreCase))?.Value ?? "";
        return new GmailEmail
        {
            Id = message.Id ?? id,
            ThreadId = message.ThreadId,
            HistoryId = message.HistoryId,
            From = Header("From"),
            To = Header("To"),
            Subject = Header("Subject"),
            BodyText = Body(message.Payload, "text/plain"),
            BodyHtml = Body(message.Payload, "text/html"),
            Snippet = message.Snippet,
            HeadersJson = JsonSerializer.Serialize(headers, JsonOptions),
            LabelsJson = JsonSerializer.Serialize(message.LabelIds ?? [], JsonOptions),
            RawGmailJson = JsonSerializer.Serialize(message, JsonOptions),
            ReceivedAtUtc = long.TryParse(message.InternalDate, out var ms)
                ? DateTimeOffset.FromUnixTimeMilliseconds(ms) : DateTimeOffset.UtcNow,
            IsInbox = message.LabelIds?.Contains("INBOX", StringComparer.OrdinalIgnoreCase) == true
        };
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await AccessTokenAsync(ct));
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"Gmail API {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}",
                null, response.StatusCode);
        }
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct)
            ?? throw new InvalidOperationException("Gmail API trả dữ liệu rỗng.");
    }

    private async Task<string> AccessTokenAsync(CancellationToken ct)
    {
        await _tokenGate.WaitAsync(ct);
        try
        {
            if (_accessToken is not null && _tokenExpiresUtc > DateTimeOffset.UtcNow.AddMinutes(2)) return _accessToken;
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = _config.ClientId,
                    ["client_secret"] = _config.ClientSecret,
                    ["refresh_token"] = _config.RefreshToken,
                    ["grant_type"] = "refresh_token"
                })
            };
            using var response = await http.SendAsync(request, ct);
            var token = await response.Content.ReadFromJsonAsync<GmailToken>(JsonOptions, ct);
            if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(token?.AccessToken))
                throw new InvalidOperationException("Không thể làm mới Gmail OAuth token.");
            _accessToken = token.AccessToken;
            _tokenExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn);
            return _accessToken;
        }
        finally { _tokenGate.Release(); }
    }

    private static string? Body(GmailPart? part, string mime)
    {
        if (part is null) return null;
        if (string.Equals(part.MimeType, mime, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(part.Body?.Data))
        {
            var value = part.Body.Data.Replace('-', '+').Replace('_', '/');
            value = value.PadRight(value.Length + (4 - value.Length % 4) % 4, '=');
            return Encoding.UTF8.GetString(Convert.FromBase64String(value));
        }
        foreach (var child in part.Parts ?? [])
            if (Body(child, mime) is { Length: > 0 } found) return found;
        return null;
    }

}

