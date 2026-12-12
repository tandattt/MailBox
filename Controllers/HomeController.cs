using System.Diagnostics;
using Mailbox.Data;
using Mailbox.Models;
using Mailbox.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mailbox.Controllers;

public sealed class HomeController(MailboxDbContext db, IOptions<GmailOptions> options) : Controller
{
    public async Task<IActionResult> Index(
        int rulePage = 1, int deliveryPage = 1, int messagePage = 1,
        string? sort = null, CancellationToken ct = default)
    {
        var gmail = options.Value;
        Response.Headers.CacheControl = "no-store";
        var address = gmail.MailboxAddress.Trim().ToLowerInvariant();
        sort = Paging.NormalizeSort(sort);
        var ruleTotal = await db.WebhookRules.CountAsync(ct);
        var deliveryTotal = await db.WebhookDeliveries.CountAsync(ct);
        var messageTotal = await db.EmailMessages.CountAsync(ct);
        rulePage = Paging.ClampPage(rulePage, ruleTotal);
        deliveryPage = Paging.ClampPage(deliveryPage, deliveryTotal);
        messagePage = Paging.ClampPage(messagePage, messageTotal);
        var rulesQuery = db.WebhookRules.AsNoTracking().AsQueryable();
        var deliveriesQuery = db.WebhookDeliveries.AsNoTracking().Include(d => d.EmailMessage).AsQueryable();
        var messagesQuery = db.EmailMessages.AsNoTracking().AsQueryable();
        rulesQuery = sort == "oldest"
            ? rulesQuery.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id)
            : rulesQuery.OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id);
        deliveriesQuery = sort == "oldest"
            ? deliveriesQuery.OrderBy(d => d.CreatedAtUtc).ThenBy(d => d.Id)
            : deliveriesQuery.OrderByDescending(d => d.CreatedAtUtc).ThenByDescending(d => d.Id);
        messagesQuery = sort == "oldest"
            ? messagesQuery.OrderBy(m => m.ReceivedAtUtc).ThenBy(m => m.Id)
            : messagesQuery.OrderByDescending(m => m.ReceivedAtUtc).ThenByDescending(m => m.Id);
        var model = new DashboardModel
        {
            MailboxAddress = gmail.MailboxAddress,
            TopicName = gmail.TopicName,
            AllowedSubscription = gmail.AllowedSubscription,
            VerificationToken = gmail.VerificationToken,
            GmailConfigured = gmail.IsReady,
            Mailbox = await db.GmailMailboxes.AsNoTracking().FirstOrDefaultAsync(m => m.Address == address, ct),
            RuleCount = await db.WebhookRules.CountAsync(r => r.Enabled, ct),
            DeliveredCount = await db.WebhookDeliveries.CountAsync(d => d.Status == "delivered", ct),
            PendingCount = await db.WebhookDeliveries.CountAsync(d => d.Status == "pending", ct),
            Sort = sort,
            RulePage = rulePage,
            DeliveryPage = deliveryPage,
            MessagePage = messagePage,
            RuleTotal = ruleTotal,
            DeliveryTotal = deliveryTotal,
            MessageTotal = messageTotal,
            Rules = await rulesQuery.Skip((rulePage - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            Deliveries = await deliveriesQuery.Skip((deliveryPage - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            RecentMessages = await messagesQuery.Skip((messagePage - 1) * Paging.PageSize).Take(Paging.PageSize).ToListAsync(ct),
            RecentNotifications = await db.GmailNotifications.AsNoTracking().OrderByDescending(n => n.ReceivedAtUtc).Take(1).ToListAsync(ct)
        };
        return View(model);
    }

    [HttpGet("/integration")]
    public IActionResult Integration()
    {
        Response.Headers.CacheControl = "no-store";
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
