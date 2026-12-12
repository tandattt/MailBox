using Mailbox.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mailbox.Data;

public static class DatabaseBootstrap
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MailboxDbContext>();
        await db.Database.MigrateAsync(ct);
        var admin = scope.ServiceProvider.GetRequiredService<IOptions<AdminBootstrapOptions>>().Value;
        if (!await db.AdminUsers.AnyAsync(ct))
        {
            if (string.IsNullOrWhiteSpace(admin.Username) || string.IsNullOrWhiteSpace(admin.PasswordSalt) ||
                string.IsNullOrWhiteSpace(admin.PasswordHash))
                throw new InvalidOperationException("AdminBootstrap chưa có salt/hash để tạo admin.");
            db.AdminUsers.Add(new AdminUser
            {
                Username = admin.Username.Trim().ToLowerInvariant(),
                PasswordSalt = admin.PasswordSalt,
                PasswordHash = admin.PasswordHash
            });
            await db.SaveChangesAsync(ct);
        }
        var gmail = scope.ServiceProvider.GetRequiredService<IOptions<GmailOptions>>().Value;
        if (!string.IsNullOrWhiteSpace(gmail.MailboxAddress) &&
            !await db.GmailMailboxes.AnyAsync(x => x.Address == gmail.MailboxAddress.ToLower(), ct))
        {
            db.GmailMailboxes.Add(new GmailMailbox { Address = gmail.MailboxAddress.Trim().ToLowerInvariant() });
            await db.SaveChangesAsync(ct);
        }
    }
}
