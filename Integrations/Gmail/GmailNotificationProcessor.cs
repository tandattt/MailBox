using System.Net.Mail;
using System.Net;
using System.Numerics;
using System.Text.Json;
using Mailbox.Data;
using Mailbox.Integrations.Gmail.Models;
using Mailbox.Services.Webhooks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mailbox.Integrations.Gmail;

public sealed class GmailNotificationProcessor(IDbContextFactory<MailboxDbContext> factory, IOptions<GmailOptions> options, ILogger<GmailNotificationProcessor> logger)
{
    private readonly GmailOptions _config = options.Value;
    public async Task ProcessDueAsync(GmailClient gmail, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var ids = await db.GmailNotifications.AsNoTracking()
            .Where(n => n.Status == "pending" && n.NextAttemptUtc <= DateTimeOffset.UtcNow)
            .OrderBy(n => n.ReceivedAtUtc).Select(n => n.Id).Take(10).ToListAsync(ct);
        foreach (var id in ids)
        {
            try { await ProcessNotificationAsync(gmail, id, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gmail notification {NotificationId} failed", id);
                await using var failedDb = await factory.CreateDbContextAsync(ct);
                var notification = await failedDb.GmailNotifications.FindAsync([id], ct);
                if (notification is null) continue;
                notification.Attempts++;
                notification.LastError = ex.Message[..Math.Min(ex.Message.Length, 2000)];
                if (notification.Attempts >= 8) notification.Status = "failed";
                else notification.NextAttemptUtc = DateTimeOffset.UtcNow.AddSeconds(Math.Min(3600, 30 * Math.Pow(2, notification.Attempts - 1)));
                failedDb.SystemEvents.Add(new SystemEvent
                {
                    Category = "gmail_notification",
                    Level = "error",
                    Message = "Notification processing failed",
                    CorrelationId = notification.PubSubMessageId,
                    DetailsJson = JsonSerializer.Serialize(new { exception = ex.GetType().Name, notification.LastError, notification.Attempts })
                });
                await failedDb.SaveChangesAsync(ct);
            }
        }
    }
    private async Task ProcessNotificationAsync(GmailClient gmail, Guid id, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var notification = await db.GmailNotifications.Include(n => n.Mailbox).SingleAsync(n => n.Id == id, ct);
        var mailbox = notification.Mailbox;
        if (string.IsNullOrWhiteSpace(mailbox.HistoryId))
            throw new InvalidOperationException("Gmail history baseline is missing.");
        if (CompareHistory(notification.HistoryId, mailbox.HistoryId) <= 0)
        {
            notification.Status = "processed";
            notification.ProcessedAtUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return;
        }
        (IReadOnlyList<string> MessageIds, string? LatestHistoryId) delta;
        try
        {
            delta = await gmail.HistoryAsync(mailbox.HistoryId, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            var watch = await gmail.WatchAsync(ct);
            var ids = await gmail.ListInboxMessageIdsSinceAsync(mailbox.LastSyncAtUtc, ct);
            delta = (ids, watch.HistoryId);
            mailbox.WatchExpiresUtc = watch.ExpiresUtc;
            db.SystemEvents.Add(new SystemEvent
            {
                Category = "gmail_recovery",
                Level = "warning",
                Message = "Expired Gmail history; inbox resynchronized",
                CorrelationId = notification.PubSubMessageId,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    previousHistoryId = mailbox.HistoryId,
                    newHistoryId = watch.HistoryId,
                    mailbox.LastSyncAtUtc,
                    messageCount = ids.Count
                })
            });
        }
        var stored = 0;
        var matched = 0;
        foreach (var messageId in delta.MessageIds)
        {
            if (await db.EmailMessages.AnyAsync(m => m.MailboxId == mailbox.Id && m.GmailMessageId == messageId, ct)) continue;
            GmailEmail email;
            try
            {
                email = await gmail.MessageAsync(messageId, ct);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                logger.LogWarning("Gmail message {MessageId} was not found for notification {NotificationId}; skipping", messageId, id);
                continue;
            }
            if (!email.IsInbox) continue;
            string? fromAddress = null;
            try { fromAddress = new MailAddress(email.From).Address.ToLowerInvariant(); }
            catch (FormatException) { /* Keep malformed From in the message log. */ }
            var message = new EmailMessage
            {
                MailboxId = mailbox.Id,
                GmailMessageId = email.Id,
                GmailThreadId = email.ThreadId,
                GmailHistoryId = email.HistoryId,
                FromHeader = email.From,
                FromAddress = fromAddress,
                ToHeader = email.To,
                Subject = email.Subject,
                Snippet = email.Snippet,
                BodyText = email.BodyText,
                BodyHtml = email.BodyHtml,
                HeadersJson = email.HeadersJson,
                LabelsJson = email.LabelsJson,
                RawGmailJson = email.RawGmailJson,
                ReceivedAtUtc = email.ReceivedAtUtc
            };
            db.EmailMessages.Add(message);
            List<WebhookRule> rules = fromAddress is null ? [] : await db.WebhookRules.AsNoTracking()
                .Where(r => r.Enabled && r.SenderEmail == fromAddress).ToListAsync(ct);
            message.MatchedRuleCount = rules.Count;
            foreach (var rule in rules)
            {
                var delivery = WebhookDeliveryFactory.Create(rule, message, _config.MailboxAddress);
                db.WebhookDeliveries.Add(delivery);
            }
            await db.SaveChangesAsync(ct);
            stored++;
            matched += rules.Count;
        }
        mailbox.HistoryId = delta.LatestHistoryId ?? notification.HistoryId;
        mailbox.LastSyncAtUtc = DateTimeOffset.UtcNow;
        notification.Status = "processed";
        notification.ProcessedAtUtc = DateTimeOffset.UtcNow;
        db.SystemEvents.Add(new SystemEvent
        {
            Category = "gmail_notification",
            Message = "Notification processed",
            CorrelationId = notification.PubSubMessageId,
            DetailsJson = JsonSerializer.Serialize(new { messageCount = stored, webhookCount = matched, mailbox.HistoryId })
        });
        await db.SaveChangesAsync(ct);
    }
    private static int CompareHistory(string left, string right) =>
        BigInteger.TryParse(left, out var a) && BigInteger.TryParse(right, out var b)
            ? a.CompareTo(b) : string.CompareOrdinal(left, right);
}

