using Mailbox.Data;
using Microsoft.EntityFrameworkCore;

namespace Mailbox.Services.Webhooks;

public sealed class WebhookDeliveryProcessor(
    IDbContextFactory<MailboxDbContext> factory,
    WebhookSender sender,
    WebhookSendCancellation cancellation)
{
    public async Task ProcessDueAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var ids = await db.WebhookDeliveries.AsNoTracking()
            .Where(d => d.Status == "pending" && d.NextAttemptUtc <= DateTimeOffset.UtcNow)
            .OrderBy(d => d.NextAttemptUtc).Select(d => d.Id).Take(20).ToListAsync(ct);

        foreach (var id in ids)
        {
            await using var deliveryDb = await factory.CreateDbContextAsync(ct);
            var delivery = await deliveryDb.WebhookDeliveries.AsNoTracking()
                .SingleAsync(d => d.Id == id, ct);
            if (delivery.Status != "pending") continue;

            var sendCancellation = cancellation.Register(id, ct);
            try
            {
                // Cancel may have committed between selecting the ID and registering the token.
                if (!await deliveryDb.WebhookDeliveries.AsNoTracking()
                    .AnyAsync(d => d.Id == id && d.Status == "pending", ct)) continue;

                var requestUrl = delivery.WebhookUrl;
                var signingSecret = delivery.SigningSecretSnapshot;
                if (delivery.RuleId is Guid ruleId)
                {
                    var rule = await deliveryDb.WebhookRules.AsNoTracking()
                        .FirstOrDefaultAsync(r => r.Id == ruleId, ct);
                    if (rule is not null)
                    {
                        requestUrl = rule.WebhookUrl;
                        signingSecret = rule.SigningSecret;
                    }
                }

                var attempt = await sender.SendAsync(delivery, requestUrl, signingSecret, sendCancellation.Token);
                var attemptCount = delivery.AttemptCount + 1;
                var attemptInCycle = attemptCount - delivery.AttemptCycleStart;
                var status = attempt.ErrorType is null ? "delivered"
                    : attemptInCycle >= 8 ? "failed" : "pending";
                var nextAttemptUtc = status == "pending"
                    ? DateTimeOffset.UtcNow.AddSeconds(Math.Min(3600, 30 * Math.Pow(2, attemptInCycle - 1)))
                    : delivery.NextAttemptUtc;
                DateTimeOffset? deliveredAtUtc = status == "delivered" ? DateTimeOffset.UtcNow : null;

                await using var transaction = await deliveryDb.Database.BeginTransactionAsync(ct);
                deliveryDb.WebhookAttempts.Add(attempt);
                await deliveryDb.SaveChangesAsync(ct);

                // A cancelled delivery must never be put back into pending by a late HTTP response.
                var updated = await deliveryDb.WebhookDeliveries
                    .Where(d => d.Id == id && d.Status == "pending")
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(d => d.AttemptCount, attemptCount)
                        .SetProperty(d => d.Status, status)
                        .SetProperty(d => d.LastStatusCode, attempt.HttpStatusCode)
                        .SetProperty(d => d.LastError, attempt.ErrorMessage)
                        .SetProperty(d => d.NextAttemptUtc, nextAttemptUtc)
                        .SetProperty(d => d.DeliveredAtUtc, deliveredAtUtc)
                        .SetProperty(d => d.SigningSecretSnapshot,
                            status == "delivered" ? "" : delivery.SigningSecretSnapshot), ct);

                if (updated == 0)
                {
                    var cancellationError = attempt.ErrorType == "Cancelled"
                        ? attempt.ErrorMessage : "Đã hủy thủ công";
                    await deliveryDb.WebhookDeliveries
                        .Where(d => d.Id == id && d.Status == "cancelled")
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(d => d.AttemptCount, attemptCount)
                            .SetProperty(d => d.LastStatusCode, attempt.HttpStatusCode)
                            .SetProperty(d => d.LastError, cancellationError), ct);
                }

                await transaction.CommitAsync(ct);
            }
            finally
            {
                cancellation.Release(id);
            }
        }
    }
}
