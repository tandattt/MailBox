using System.Text.Json;
using Mailbox.Data;
using Mailbox.Services.Webhooks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mailbox.Services;

public sealed class MailboxWorker(IServiceScopeFactory scopes, IDbContextFactory<MailboxDbContext> factory, IOptions<GmailOptions> options, ILogger<MailboxWorker> logger) : BackgroundService
{
    private readonly GmailOptions _config = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                if (_config.IsReady)
                {
                    var gmail = scope.ServiceProvider.GetRequiredService<GmailClient>();
                    await scope.ServiceProvider.GetRequiredService<GmailWatchService>().EnsureAsync(gmail, stoppingToken);
                    await scope.ServiceProvider.GetRequiredService<GmailNotificationProcessor>().ProcessDueAsync(gmail, stoppingToken);
                }
                await scope.ServiceProvider.GetRequiredService<WebhookDeliveryProcessor>().ProcessDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Mailbox worker failed; retrying");
                await LogWorkerErrorAsync(ex, stoppingToken);
            }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task LogWorkerErrorAsync(Exception ex, CancellationToken ct)
    {
        try
        {
            await using var db = await factory.CreateDbContextAsync(ct);
            db.SystemEvents.Add(new SystemEvent
            {
                Category = "worker",
                Level = "error",
                Message = "Mailbox worker failed",
                DetailsJson = JsonSerializer.Serialize(new
                {
                    exception = ex.GetType().Name,
                    message = ex.Message[..Math.Min(ex.Message.Length, 1500)]
                })
            });
            await db.SaveChangesAsync(ct);
        }
        catch (Exception logError) { logger.LogWarning(logError, "Could not persist worker error"); }
    }
}

