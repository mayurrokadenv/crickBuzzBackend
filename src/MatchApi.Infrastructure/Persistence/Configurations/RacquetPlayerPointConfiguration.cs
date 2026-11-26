using MatchApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MatchApi.Infrastructure.Persistence.Configurations;

public class RacquetPlayerPointConfiguration : IEntityTypeConfiguration<RacquetPlayerPoint>
{
    public void Configure(EntityTypeBuilder<RacquetPlayerPoint> builder)
    {
        builder.ToTable("RacquetPlayerPoints");

        builder.HasKey(p => p.Id);

        // The Id is created in code (BaseEntity), so EF must INSERT a new point added to an
        // existing match. Without this EF treats it as an existing row and runs an UPDATE
        // that affects 0 rows (DbUpdateConcurrencyException).
        builder.Property(p => p.Id).ValueGeneratedNever();

        // No foreign key to Players on purpose, so the existing delete-player flow is not blocked.
        builder.Property(p => p.PlayerId).IsRequired();
        builder.Property(p => p.SetNumber).IsRequired();
        builder.Property(p => p.Points).IsRequired();

        // One row per player per game.
        builder.HasIndex(p => new { p.RacquetMatchId, p.PlayerId, p.SetNumber })
            .IsUnique();
    }
}
