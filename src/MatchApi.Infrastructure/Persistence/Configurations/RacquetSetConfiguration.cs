using MatchApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MatchApi.Infrastructure.Persistence.Configurations;

public class RacquetSetConfiguration : IEntityTypeConfiguration<RacquetSet>
{
    public void Configure(EntityTypeBuilder<RacquetSet> builder)
    {
        builder.ToTable("RacquetSets");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.SetNumber).IsRequired();
        builder.Property(s => s.TeamA).IsRequired();
        builder.Property(s => s.TeamB).IsRequired();

        // Game 1, 2 and 3 appear only once per match.
        builder.HasIndex(s => new { s.RacquetMatchId, s.SetNumber })
            .IsUnique();
    }
}
