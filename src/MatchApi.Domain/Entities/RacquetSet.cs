using MatchApi.Domain.Common;

namespace MatchApi.Domain.Entities;

// Score of one game (Set 1, 2 or 3) of a Badminton / Pickleball match (table dbo.RacquetSets).
// TeamA = home team points, TeamB = away team points.
public class RacquetSet : BaseEntity
{
    public Guid RacquetMatchId { get; private set; }

    public int SetNumber { get; private set; }

    public int TeamA { get; private set; }

    public int TeamB { get; private set; }

    public static RacquetSet Create(Guid racquetMatchId, int setNumber) => new()
    {
        RacquetMatchId = racquetMatchId,
        SetNumber = setNumber
    };

    public void SetScore(int teamA, int teamB)
    {
        if (TeamA == teamA && TeamB == teamB)
            return;

        TeamA = teamA;
        TeamB = teamB;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
