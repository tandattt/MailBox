using Microsoft.EntityFrameworkCore;

namespace Mailbox.Data;

public sealed class MailboxDbContext(DbContextOptions<MailboxDbContext> options) : DbContext(options)
{
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<GmailMailbox> GmailMailboxes => Set<GmailMailbox>();
    public DbSet<WebhookRule> WebhookRules => Set<WebhookRule>();
    public DbSet<GmailNotification> GmailNotifications => Set<GmailNotification>();
    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();
    public DbSet<WebhookAttempt> WebhookAttempts => Set<WebhookAttempt>();
    public DbSet<SystemEvent> SystemEvents => Set<SystemEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MailboxDbContext).Assembly);
}
