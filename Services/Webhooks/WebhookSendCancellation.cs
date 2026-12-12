using System.Collections.Concurrent;

namespace Mailbox.Services.Webhooks;

public sealed class WebhookSendCancellation
{
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _active = new();

    public CancellationTokenSource Register(Guid deliveryId, CancellationToken stoppingToken)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        if (_active.TryAdd(deliveryId, source)) return source;
        source.Dispose();
        throw new InvalidOperationException($"Delivery {deliveryId} is already being sent.");
    }

    public bool IsActive(Guid deliveryId) => _active.ContainsKey(deliveryId);

    public void Cancel(Guid deliveryId)
    {
        if (!_active.TryGetValue(deliveryId, out var source)) return;
        try { source.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    public void Release(Guid deliveryId)
    {
        if (_active.TryRemove(deliveryId, out var source)) source.Dispose();
    }
}
