using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mailbox.Data;
using Microsoft.EntityFrameworkCore;

namespace Mailbox.Services.Auth;

public sealed class AdminAuthService(IDbContextFactory<MailboxDbContext> factory)
{
    public async Task<(bool Success, TimeSpan? LockedFor)> TryLoginAsync(
        string username, string password, string? remoteIp, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var admin = await db.AdminUsers.FromSqlRaw("SELECT * FROM admin_users WHERE \"Username\" = 'admin' FOR UPDATE")
            .SingleAsync(ct);
        var now = DateTimeOffset.UtcNow;
        if (admin.LockedUntilUtc > now)
        {
            db.SystemEvents.Add(new SystemEvent
            {
                Category = "authentication",
                Level = "warning",
                Message = "Login blocked by lockout",
                DetailsJson = JsonSerializer.Serialize(new
                {
                    remoteIp,
                    attemptedUsername = username[..Math.Min(username.Length, 100)],
                    admin.LockedUntilUtc
                })
            });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return (false, admin.LockedUntilUtc - now);
        }
        var usernameValid = FixedTimeEquals(username.Trim().ToLowerInvariant(), admin.Username);
        var passwordValid = VerifyPassword(password, admin);
        var success = usernameValid && passwordValid;
        if (success)
        {
            admin.FailedAttempts = 0;
            admin.LockedUntilUtc = null;
            admin.LastLoginAtUtc = now;
        }
        else
        {
            admin.FailedAttempts++;
            if (admin.FailedAttempts >= 3)
            {
                var seconds = Math.Min(86400, 30 * Math.Pow(2, Math.Min(12, admin.FailedAttempts - 3)));
                admin.LockedUntilUtc = now.AddSeconds(seconds);
            }
        }
        db.SystemEvents.Add(new SystemEvent
        {
            Category = "authentication",
            Level = success ? "info" : "warning",
            Message = success ? "Admin login succeeded" : admin.LockedUntilUtc > now ? "Admin login locked" : "Admin login failed",
            DetailsJson = JsonSerializer.Serialize(new { remoteIp, attemptedUsername = username[..Math.Min(username.Length, 100)], admin.FailedAttempts })
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (success, admin.LockedUntilUtc is { } until ? until - now : null);
    }

    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(left)),
            SHA256.HashData(Encoding.UTF8.GetBytes(right)));

    private static bool VerifyPassword(string password, AdminUser admin)
    {
        try
        {
            var salt = Convert.FromBase64String(admin.PasswordSalt);
            var expected = Convert.FromBase64String(admin.PasswordHash);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210_000, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException) { return false; }
    }
}

