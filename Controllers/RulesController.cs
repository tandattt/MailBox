using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;
using Mailbox.Data;
using Mailbox.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mailbox.Controllers;

[Route("rules")]
public sealed class RulesController(
    MailboxDbContext db,
    IOptions<GmailOptions> options,
    IWebHostEnvironment environment,
    WebhookSendCancellation cancellation) : Controller
{
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RuleForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid || !TryNormalizeEmail(form.SenderEmail, out var sender) || !ValidUrl(form.WebhookUrl))
        {
            TempData["Error"] = "Nhập email người gửi hợp lệ và URL HTTPS của webhook.";
            return RedirectToAction("Index", "Home")!;
        }
        var url = form.WebhookUrl.Trim();
        if (await db.WebhookRules.AnyAsync(r => r.SenderEmail == sender && r.WebhookUrl == url, ct))
        {
            TempData["Error"] = "Quy tắc này đã tồn tại.";
            return RedirectToAction("Index", "Home")!;
        }
        db.WebhookRules.Add(new WebhookRule
        {
            SenderEmail = sender,
            WebhookUrl = url,
            SigningSecret = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32))
        });
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã tạo webhook. Hãy gửi thử để kiểm tra.";
        return RedirectToAction("Index", "Home")!;
    }

    [HttpPost("{id:guid}/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(Guid id, RuleForm form, CancellationToken ct)
    {
        var rule = await db.WebhookRules.FindAsync([id], ct);
        if (rule is null) return NotFound();
        if (!ModelState.IsValid || !TryNormalizeEmail(form.SenderEmail, out var sender) || !ValidUrl(form.WebhookUrl))
        {
            TempData["Error"] = "Nhập email người gửi hợp lệ và URL HTTPS của webhook.";
            return RedirectToAction("Index", "Home")!;
        }
        var url = form.WebhookUrl.Trim();
        if (await db.WebhookRules.AnyAsync(r => r.Id != id && r.SenderEmail == sender && r.WebhookUrl == url, ct))
        {
            TempData["Error"] = "Quy tắc này đã tồn tại.";
            return RedirectToAction("Index", "Home")!;
        }
        if (rule.SenderEmail == sender && rule.WebhookUrl == url)
        {
            TempData["Success"] = "Quy tắc không có thay đổi.";
            return RedirectToAction("Index", "Home")!;
        }

        var previousSender = rule.SenderEmail;
        var previousUrl = rule.WebhookUrl;
        rule.SenderEmail = sender;
        rule.WebhookUrl = url;
        rule.UpdatedAtUtc = DateTimeOffset.UtcNow;
        db.SystemEvents.Add(new SystemEvent
        {
            Category = "webhook_rule",
            Level = "info",
            Message = "Webhook rule updated",
            CorrelationId = rule.Id.ToString(),
            DetailsJson = JsonSerializer.Serialize(new
            {
                previousSender,
                previousUrl,
                sender,
                url
            })
        });
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã cập nhật quy tắc. Các lần gửi tiếp theo sẽ dùng URL mới; log cũ vẫn giữ URL đã gửi.";
        return RedirectToAction("Index", "Home")!;
    }

    [HttpPost("{id:guid}/toggle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(Guid id, CancellationToken ct)
    {
        var rule = await db.WebhookRules.FindAsync([id], ct);
        if (rule is null) return NotFound();
        rule.Enabled = !rule.Enabled;
        rule.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return RedirectToAction("Index", "Home")!;
    }

    [HttpPost("{id:guid}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var rule = await db.WebhookRules.FindAsync([id], ct);
        if (rule is null) return NotFound();
        var pending = await db.WebhookDeliveries
            .Where(d => d.RuleId == id && d.Status == "pending")
            .ToListAsync(ct);
        foreach (var delivery in pending)
        {
            delivery.Status = "cancelled";
            delivery.SigningSecretSnapshot = "";
        }
        db.WebhookRules.Remove(rule);
        await db.SaveChangesAsync(ct);
        foreach (var delivery in pending) cancellation.Cancel(delivery.Id);
        TempData["Success"] = "Đã xóa quy tắc. Lịch sử gửi vẫn được giữ.";
        return RedirectToAction("Index", "Home")!;
    }

    [HttpPost("{id:guid}/test")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test(Guid id, CancellationToken ct)
    {
        var rule = await db.WebhookRules.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null) return NotFound();
        db.WebhookDeliveries.Add(WebhookDeliveryFactory.Create(rule, null, options.Value.MailboxAddress));
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã xếp hàng gửi email thử. Xem trạng thái bên dưới.";
        return RedirectToAction("Index", "Home")!;
    }

    [HttpPost("deliveries/{id:guid}/retry")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Retry(Guid id, CancellationToken ct)
    {
        var delivery = await db.WebhookDeliveries.FindAsync([id], ct);
        if (delivery is null) return NotFound();
        if ((delivery.Status is "failed" or "cancelled") && delivery.RuleId is Guid ruleId)
        {
            if (cancellation.IsActive(id))
            {
                TempData["Error"] = "Lần gửi đang dừng. Hãy thử lại sau khi quá trình hủy hoàn tất.";
                return RedirectToAction("Delivery", "Logs", new { id })!;
            }
            var rule = await db.WebhookRules.AsNoTracking().FirstOrDefaultAsync(r => r.Id == ruleId, ct);
            if (rule is null)
            {
                TempData["Error"] = "Quy tắc không còn tồn tại nên không thể gửi lại.";
                return RedirectToAction("Delivery", "Logs", new { id })!;
            }
            var previousUrl = delivery.WebhookUrl;
            delivery.SigningSecretSnapshot = rule.SigningSecret;
            delivery.AttemptCycleStart = delivery.AttemptCount;
            delivery.Status = "pending";
            delivery.NextAttemptUtc = DateTimeOffset.UtcNow;
            delivery.LastStatusCode = null;
            delivery.LastError = null;
            db.SystemEvents.Add(new SystemEvent
            {
                Category = "webhook_delivery",
                Level = "info",
                Message = "Webhook delivery manually retried",
                CorrelationId = delivery.Id.ToString(),
                DetailsJson = JsonSerializer.Serialize(new
                {
                    delivery.RuleId,
                    previousUrl,
                    targetUrl = rule.WebhookUrl,
                    previousAttemptCount = delivery.AttemptCount
                })
            });
            await db.SaveChangesAsync(ct);
            TempData["Success"] = "Đã xếp hàng gửi lại bằng URL hiện tại của quy tắc.";
        }
        else TempData["Error"] = "Chỉ có thể gửi lại lần gửi đã thất bại hoặc đã hủy.";
        return RedirectToAction("Delivery", "Logs", new { id })!;
    }

    [HttpPost("deliveries/{id:guid}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelDelivery(Guid id, CancellationToken ct)
    {
        if (!await db.WebhookDeliveries.AsNoTracking().AnyAsync(d => d.Id == id, ct)) return NotFound();
        var changed = await db.WebhookDeliveries
            .Where(d => d.Id == id && d.Status == "pending")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(d => d.Status, "cancelled")
                .SetProperty(d => d.SigningSecretSnapshot, "")
                .SetProperty(d => d.LastError, "Đã hủy thủ công"), ct);
        if (changed == 1)
        {
            cancellation.Cancel(id);
            db.SystemEvents.Add(new SystemEvent
            {
                Category = "webhook_delivery",
                Level = "info",
                Message = "Webhook delivery cancelled",
                CorrelationId = id.ToString()
            });
            await db.SaveChangesAsync(ct);
            TempData["Success"] = "Đã hủy lịch gửi và yêu cầu dừng request đang chạy.";
        }
        else TempData["Error"] = "Lần gửi này đã kết thúc hoặc đã được hủy.";
        return RedirectToAction("Delivery", "Logs", new { id })!;
    }

    private bool ValidUrl(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var url) ||
            !string.IsNullOrEmpty(url.UserInfo) || !string.IsNullOrEmpty(url.Fragment)) return false;
        if (url.Scheme == Uri.UriSchemeHttps) return true;
        return environment.IsDevelopment() && url.Scheme == Uri.UriSchemeHttp &&
            (url.Host == "localhost" || url.Host == "127.0.0.1");
    }

    private static bool TryNormalizeEmail(string input, out string email)
    {
        email = "";
        try
        {
            var parsed = new MailAddress(input.Trim());
            if (!string.Equals(parsed.Address, input.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
            email = parsed.Address.ToLowerInvariant();
            return true;
        }
        catch (FormatException) { return false; }
    }
}
