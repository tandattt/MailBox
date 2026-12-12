using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mailbox.Data;

namespace Mailbox.Services.Webhooks;

public sealed class WebhookSender(HttpClient http)
{
    public async Task<WebhookAttempt> SendAsync(
        WebhookDelivery delivery, string requestUrl, string signingSecret, CancellationToken ct)
    {
        var started = DateTimeOffset.UtcNow;
        var timer = Stopwatch.StartNew();
        var bodyBytes = Encoding.UTF8.GetBytes(delivery.PayloadJson);
        var attempt = new WebhookAttempt
        {
            DeliveryId = delivery.Id,
            Number = delivery.AttemptCount + 1,
            RequestUrl = requestUrl,
            StartedAtUtc = started,
            RequestBodySha256 = Convert.ToHexStringLower(SHA256.HashData(bodyBytes))
        };
        try
        {
            var timestamp = started.ToUnixTimeSeconds().ToString();
            attempt.RequestTimestamp = started.ToUnixTimeSeconds();
            var signature = Convert.ToHexStringLower(HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(signingSecret),
                Encoding.UTF8.GetBytes(timestamp + "." + delivery.PayloadJson)));
            using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = new StringContent(delivery.PayloadJson, Encoding.UTF8, "application/json")
            };
            request.Headers.TryAddWithoutValidation("X-Mailbox-Event-Id", delivery.EventId);
            request.Headers.TryAddWithoutValidation("X-Mailbox-Timestamp", timestamp);
            request.Headers.TryAddWithoutValidation("X-Mailbox-Signature", "sha256=" + signature);
            using var response = await http.SendAsync(request, ct);
            attempt.HttpStatusCode = (int)response.StatusCode;
            attempt.ResponseHeadersJson = JsonSerializer.Serialize(
                response.Headers.Concat(response.Content.Headers)
                    .GroupBy(h => h.Key, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.SelectMany(h => h.Value).ToArray()));
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync(ct);
                attempt.ResponseBodySnippet = responseBody[..Math.Min(responseBody.Length, 2000)];
                attempt.ErrorType = "HttpStatus";
                attempt.ErrorMessage = $"HTTP {(int)response.StatusCode}";
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            attempt.ErrorType = "Cancelled";
            attempt.ErrorMessage = "Đã hủy trong khi gửi.";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException)
        {
            attempt.ErrorType = ex.GetType().Name;
            attempt.ErrorMessage = ex.Message[..Math.Min(ex.Message.Length, 2000)];
        }
        finally
        {
            timer.Stop();
            attempt.CompletedAtUtc = DateTimeOffset.UtcNow;
            attempt.DurationMs = timer.ElapsedMilliseconds;
        }
        return attempt;
    }
}

