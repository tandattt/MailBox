using System.ComponentModel.DataAnnotations;

namespace Mailbox.Models;

public sealed class LoginForm
{
    [Required] public string Username { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

