using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mailbox.Data;

public sealed class MailboxDbContextFactory : IDesignTimeDbContextFactory<MailboxDbContext>
{
    public MailboxDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json")
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connection = configuration.GetConnectionString("Mailbox")
            ?? throw new InvalidOperationException("ConnectionStrings:Mailbox chưa được cấu hình.");
        var options = new DbContextOptionsBuilder<MailboxDbContext>()
            .UseNpgsql(connection)
            .Options;
        return new MailboxDbContext(options);
    }
}
