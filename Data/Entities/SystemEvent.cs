namespace Mailbox.Data.Entities;

public sealed class SystemEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Category { get; set; } = "";
    public string Level { get; set; } = "info";
    public string Message { get; set; } = "";
    public string? DetailsJson { get; set; }
    public string? CorrelationId { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

