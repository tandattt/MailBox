using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mailbox.Data.Configurations;

public sealed class SystemEventConfiguration : IEntityTypeConfiguration<SystemEvent>
{
    public void Configure(EntityTypeBuilder<SystemEvent> e)
    {
        e.ToTable("system_events");
        e.HasKey(x => x.Id);
        e.HasIndex(x => new { x.Category, x.OccurredAtUtc });
        e.HasIndex(x => x.OccurredAtUtc);
        e.Property(x => x.Category).HasMaxLength(60);
        e.Property(x => x.Level).HasMaxLength(20);
        e.Property(x => x.Message).HasMaxLength(2000);
        e.Property(x => x.CorrelationId).HasMaxLength(200);
        e.Property(x => x.DetailsJson).HasColumnType("jsonb");
    }
}


