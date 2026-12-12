using System.Text.Json;
using Mailbox.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mailbox.Integrations.Gmail;

public sealed class GmailWatchService(IDbContextFactory<MailboxDbContext> factory, IOptions<GmailOptions> options, ILogger<GmailWatchService> logger)
{
    private readonly GmailOptions _config = options.Value;
    public async Task EnsureAsync(GmailClient gmail, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var mailbox = await db.GmailMailboxes.SingleAsync(m => m.Address == _config.MailboxAddress.ToLower(), ct);
        if (mailbox.WatchExpiresUtc is { } expires && expires > DateTimeOffset.UtcNow.AddDays(1)) return;
        var watch = await gmail.WatchAsync(ct);
        mailbox.HistoryId ??= watch.HistoryId;
        mailbox.WatchExpiresUtc = watch.ExpiresUtc ?? DateTimeOffset.UtcNow.AddDays(1);
        db.SystemEvents.Add(new SystemEvent
        {
            Category = "gmail_watch",
            Message = "Gmail watch started or renewed",
            DetailsJson = JsonSerializer.Serialize(new { watch.HistoryId, watch.ExpiresUtc })
        });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Gmail watch active until {ExpiresUtc}", watch.ExpiresUtc);
    }
}

