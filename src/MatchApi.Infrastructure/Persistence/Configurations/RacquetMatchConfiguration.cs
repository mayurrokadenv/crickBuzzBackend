using MatchApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MatchApi.Infrastructure.Persistence.Configurations;

public class RacquetMatchConfiguration : IEntityTypeConfiguration<RacquetMatch>
{
    public void Configure(EntityTypeBuilder<RacquetMatch> builder)
    {
        builder.ToTable("RacquetMatches");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.UpdatedAtUtc).IsConcurrencyToken();
        builder.Ignore(m => m.Version);

        // One racquet match per fixture; deleting the fixture deletes its racquet match.
        builder.HasIndex(m => m.FixtureId)
            .IsUnique();

        builder.HasOne(m => m.Fixture)
            .WithMany()
            .HasForeignKey(m => m.FixtureId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(m => m.Sets)
            .WithOne()
            .HasForeignKey(s => s.RacquetMatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(m => m.PlayerPoints)
            .WithOne()
            .HasForeignKey(p => p.RacquetMatchId)
            .OnDelete(DeleteBehavior.Cascade);

        // Calculated from the scores, not stored.
        builder.Ignore(m => m.Rules);
        builder.Ignore(m => m.GamesWonA);
        builder.Ignore(m => m.GamesWonB);
        builder.Ignore(m => m.IsMatchDecided);
        builder.Ignore(m => m.WinnerTeamId);
        builder.Ignore(m => m.CurrentSet);
        builder.Ignore(m => m.IsLive);
    }
}
