namespace Mailbox.Options;

public sealed class AdminBootstrapOptions
{
    public string Username { get; set; } = "admin";
    public string PasswordSalt { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

