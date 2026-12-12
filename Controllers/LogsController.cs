using Mailbox.Data;
using Mailbox.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mailbox.Controllers;

[Route("logs")]
public sealed class LogsController(MailboxDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        int page = 1, int deliveryPage = 1, int notificationPage = 1, int eventPage = 1,
        string? sender = null, string? sort = null, CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "no-store";
        sort = Paging.NormalizeSort(sort);
        sender = sender?.Trim().ToLowerInvariant();
        if (sender?.Length > 320) sender = sender[..320];
        var mailQuery = db.EmailMessages.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(sender)) mailQuery = mailQuery.Where(m => m.FromAddress == sender);
        var deliveryQuery = db.WebhookDeliveries.AsNoTracking().AsQueryable();
        var notificationQuery = db.GmailNotifications.AsNoTracking().AsQueryable();
        var eventQuery = db.SystemEvents.AsNoTracking().AsQueryable();
        var totalMessages = await mailQuery.CountAsync(ct);
        var totalDeliveries = await deliveryQuery.CountAsync(ct);
        var totalNotifications = await notificationQuery.CountAsync(ct);
        var totalEvents = await eventQuery.CountAsync(ct);
        page = Paging.ClampPage(page, totalMessages);
        deliveryPage = Paging.ClampPage(deliveryPage, totalDeliveries);
        notificationPage = Paging.ClampPage(notificationPage, totalNotifications);
        eventPage = Paging.ClampPage(eventPage, totalEvents);
        mailQuery = sort == "oldest"
            ? mailQuery.OrderBy(m => m.ReceivedAtUtc).ThenBy(m => m.Id)
            : mailQuery.OrderByDescending(m => m.ReceivedAtUtc).ThenByDescending(m => m.Id);
        deliveryQuery = sort == "oldest"
            ? deliveryQuery.OrderBy(d => d.CreatedAtUtc).ThenBy(d => d.Id)
            : deliveryQuery.OrderByDescending(d => d.CreatedAtUtc).ThenByDescending(d => d.Id);
        notificationQuery = sort == "oldest"
            ? notificationQuery.OrderBy(n => n.ReceivedAtUtc).ThenBy(n => n.Id)
            : notificationQuery.OrderByDescending(n => n.ReceivedAtUtc).ThenByDescending(n => n.Id);
        eventQuery = sort == "oldest"
            ? eventQuery.OrderBy(e => e.OccurredAtUtc).ThenBy(e => e.Id)
            : eventQuery.OrderByDescending(e => e.OccurredAtUtc).ThenByDescending(e => e.Id);
        return View(new LogIndexModel
        {
            Page = page,
            DeliveryPage = deliveryPage,
            NotificationPage = notificationPage,
            EventPage = eventPage,
            SenderFilter = sender,
            Sort = sort,
            TotalMessages = totalMessages,
            TotalDeliveries = totalDeliveries,
            TotalNotifications = totalNotifications,
            TotalEvents = totalEvents,
            Messages = await mailQuery.Skip((page - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            Notifications = await notificationQuery.Skip((notificationPage - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            Deliveries = await deliveryQuery.Skip((deliveryPage - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            Events = await eventQuery.Skip((eventPage - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct)
        });
    }

    [HttpGet("emails/{id:guid}")]
    public async Task<IActionResult> Email(Guid id, int page = 1, string? sort = null, CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "no-store";
        var email = await db.EmailMessages.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);
        if (email is null) return NotFound();
        sort = Paging.NormalizeSort(sort);
        var query = db.WebhookDeliveries.AsNoTracking().Where(d => d.EmailMessageId == id);
        var total = await query.CountAsync(ct);
        page = Paging.ClampPage(page, total);
        query = sort == "oldest"
            ? query.OrderBy(d => d.CreatedAtUtc).ThenBy(d => d.Id)
            : query.OrderByDescending(d => d.CreatedAtUtc).ThenByDescending(d => d.Id);
        return View(new EmailDetailModel
        {
            Email = email,
            Deliveries = await query.Skip((page - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            TotalDeliveries = total,
            Page = page,
            Sort = sort
        });
    }

    [HttpGet("deliveries/{id:guid}")]
    public async Task<IActionResult> Delivery(Guid id, int page = 1, string? sort = null, CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "no-store";
        var delivery = await db.WebhookDeliveries.AsNoTracking().Include(d => d.EmailMessage).Include(d => d.Rule)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (delivery is null) return NotFound();
        sort = Paging.NormalizeSort(sort);
        var query = db.WebhookAttempts.AsNoTracking().Where(a => a.DeliveryId == id);
        var total = await query.CountAsync(ct);
        page = Paging.ClampPage(page, total);
        query = sort == "oldest"
            ? query.OrderBy(a => a.StartedAtUtc).ThenBy(a => a.Id)
            : query.OrderByDescending(a => a.StartedAtUtc).ThenByDescending(a => a.Id);
        return View(new DeliveryDetailModel
        {
            Delivery = delivery,
            Attempts = await query.Skip((page - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            TotalAttempts = total,
            Page = page,
            Sort = sort
        });
    }

    [HttpGet("notifications/{id:guid}")]
    public async Task<IActionResult> Notification(Guid id, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var notification = await db.GmailNotifications.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, ct);
        return notification is null ? NotFound() : View(notification);
    }
}
