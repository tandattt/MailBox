using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mailbox.Data;
using Mailbox.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Mailbox.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class GmailPushController(
    MailboxDbContext db,
    IOptions<GmailOptions> options,
    ILogger<GmailPushController> logger) : ControllerBase
{
    [HttpPost("/gmail/push")]
    [HttpPost("/gmail/push/{routeToken}")]
    [RequestSizeLimit(65536)]
    [Consumes("application/json")]
    public async Task<IActionResult> Receive(
        [FromBody] PubSubEnvelope? input,
        [FromQuery] string? token,
        [FromRoute] string? routeToken,
        CancellationToken ct)
    {
        var config = options.Value;
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = Request.Headers.UserAgent.ToString();
        var rawQuery = Request.QueryString.Value ?? "";
        var headerToken = Request.Headers["X-Verification-Token"].ToString();

        // Support token in query string, route path, or custom header
        var effectiveToken = !string.IsNullOrWhiteSpace(token) ? token :
                             !string.IsNullOrWhiteSpace(routeToken) ? routeToken :
                             !string.IsNullOrWhiteSpace(headerToken) ? headerToken : null;

        logger.LogInformation("📥 [GmailPush] Request received from {IP} | UA: {UserAgent} | Path: {Path} | Query: '{Query}' | TokenLen: {TokenLen}",
            ip, userAgent, Request.Path, rawQuery, effectiveToken?.Length ?? 0);

        if (string.IsNullOrWhiteSpace(config.VerificationToken) ||
            string.IsNullOrWhiteSpace(effectiveToken) || !Equal(effectiveToken, config.VerificationToken))
        {
            logger.LogWarning("❌ [GmailPush] 401 Unauthorized: Invalid or missing token! Received='{Received}', Expected='{Expected}'",
                effectiveToken, config.VerificationToken);

            await RecordEventAsync("gmail_push", "warning", "Push 401 Unauthorized: Token missing or invalid",
                new { ip, userAgent, path = Request.Path.Value, query = rawQuery, receivedToken = effectiveToken, expectedToken = config.VerificationToken }, ct);

            return Unauthorized(new { error = "Invalid or missing token", receivedQuery = rawQuery });
        }

        if (input is null)
        {
            logger.LogWarning("❌ [GmailPush] 400 Bad Request: Request body is null or empty");
            await RecordEventAsync("gmail_push", "warning", "Push 400: Body is null", new { ip, userAgent }, ct);
            return BadRequest(new { error = "Body is required" });
        }

        if (input.Subscription != config.AllowedSubscription)
        {
            logger.LogWarning("❌ [GmailPush] 400 Bad Request: Subscription mismatch! Received='{Received}', Expected='{Expected}'",
                input.Subscription, config.AllowedSubscription);

            await RecordEventAsync("gmail_push", "warning", "Push 400: Subscription mismatch",
                new { received = input.Subscription, expected = config.AllowedSubscription }, ct);

            return BadRequest(new { error = "Subscription mismatch", received = input.Subscription, expected = config.AllowedSubscription });
        }

        if (string.IsNullOrWhiteSpace(input.Message?.MessageId) || string.IsNullOrWhiteSpace(input.Message.Data))
        {
            logger.LogWarning("❌ [GmailPush] 400 Bad Request: MessageId or Data is missing in PubSub message");
            await RecordEventAsync("gmail_push", "warning", "Push 400: MessageId or Data missing",
                new { messageId = input.Message?.MessageId, hasData = !string.IsNullOrWhiteSpace(input.Message?.Data) }, ct);
            return BadRequest(new { error = "MessageId or Data is missing" });
        }

        try
        {
            var bytes = Convert.FromBase64String(input.Message.Data);
            var notice = JsonSerializer.Deserialize<GmailNotice>(bytes, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            if (notice is null || !string.Equals(notice.EmailAddress, config.MailboxAddress, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(notice.HistoryId))
            {
                logger.LogWarning("❌ [GmailPush] 400 Bad Request: Notice email mismatch or historyId missing. Email='{Email}', Expected='{Expected}', HistoryId='{HistoryId}'",
                    notice?.EmailAddress, config.MailboxAddress, notice?.HistoryId);

                await RecordEventAsync("gmail_push", "warning", "Push 400: Notice email mismatch or historyId missing",
                    new { noticeEmail = notice?.EmailAddress, expectedEmail = config.MailboxAddress, historyId = notice?.HistoryId }, ct);

                return BadRequest(new { error = "Notice email mismatch or historyId missing" });
            }

            if (await db.GmailNotifications.AnyAsync(n => n.PubSubMessageId == input.Message.MessageId, ct))
            {
                logger.LogInformation("ℹ️ [GmailPush] Duplicate notification {MessageId}, skipping", input.Message.MessageId);
                return NoContent();
            }

            var mailbox = await db.GmailMailboxes.SingleAsync(m => m.Address == config.MailboxAddress.ToLower(), ct);
            db.GmailNotifications.Add(new GmailNotification
            {
                MailboxId = mailbox.Id,
                PubSubMessageId = input.Message.MessageId,
                Subscription = input.Subscription,
                HistoryId = notice.HistoryId,
                DeliveryAttempt = input.DeliveryAttempt,
                PublishedAtUtc = input.Message.PublishTime,
                RawPayloadJson = JsonSerializer.Serialize(input, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            });

            await RecordEventAsync("gmail_push", "info", "Gmail notification received and saved",
                new { messageId = input.Message.MessageId, historyId = notice.HistoryId, deliveryAttempt = input.DeliveryAttempt }, ct);

            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { }

            logger.LogInformation("✅ [GmailPush] 204 Success: Saved notification PubSubMessageId={MessageId}, HistoryId={HistoryId}",
                input.Message.MessageId, notice.HistoryId);

            return NoContent();
        }
        catch (Exception e) when (e is FormatException or JsonException)
        {
            logger.LogError(e, "❌ [GmailPush] 400 Bad Request: Exception parsing payload");
            await RecordEventAsync("gmail_push", "error", "Push 400: Exception parsing payload",
                new { error = e.Message, rawData = input.Message?.Data }, ct);
            return BadRequest(new { error = "Exception parsing payload", details = e.Message });
        }
    }

    private async Task RecordEventAsync(string category, string level, string message, object details, CancellationToken ct)
    {
        try
        {
            db.SystemEvents.Add(new SystemEvent
            {
                Category = category,
                Level = level,
                Message = message,
                DetailsJson = JsonSerializer.Serialize(details, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            });
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not record system event");
        }
    }

    private static bool Equal(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(left)),
            SHA256.HashData(Encoding.UTF8.GetBytes(right)));
}
