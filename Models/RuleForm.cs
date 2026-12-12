using System.ComponentModel.DataAnnotations;

namespace Mailbox.Models;

public sealed class RuleForm
{
    [Required, EmailAddress, StringLength(320)] public string SenderEmail { get; set; } = "";
    [Required, Url, StringLength(2048)] public string WebhookUrl { get; set; } = "";
}

