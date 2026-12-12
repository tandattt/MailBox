using System.Text.Json;

namespace Mailbox.Services.Webhooks;

public static class WebhookDeliveryFactory
{
    private static readonly JsonSerializerOptions PayloadJsonOptions = new(JsonSerializerDefaults.Web);
    public static WebhookDelivery Create(WebhookRule rule, EmailMessage? message, string mailboxAddress)
    {
        var delivery = new WebhookDelivery
        {
            RuleId = rule.Id,
            EmailMessageId = message?.Id,
            SenderEmail = rule.SenderEmail,
            WebhookUrl = rule.WebhookUrl,
            SigningSecretSnapshot = rule.SigningSecret,
            IsTest = message is null
        };
        delivery.EventId = delivery.Id.ToString("N");
        var payload = new EmailWebhookPayload
        {
            EventId = delivery.EventId,
            MessageId = message?.GmailMessageId ?? "test-" + Guid.NewGuid().ToString("N"),
            Mailbox = mailboxAddress,
            From = message?.FromHeader ?? rule.SenderEmail,
            To = message?.ToHeader ?? mailboxAddress,
            Subject = message?.Subject ?? "Mailbox webhook test",
            BodyText = message is null ? "Đây là email thử. Mã xác nhận: 123456" : message.BodyText,
            BodyHtml = message?.BodyHtml,
            ReceivedAtUtc = message?.ReceivedAtUtc ?? DateTimeOffset.UtcNow,
            IsTest = message is null
        };
        delivery.PayloadJson = JsonSerializer.Serialize(payload, PayloadJsonOptions);
        return delivery;
    }
}

