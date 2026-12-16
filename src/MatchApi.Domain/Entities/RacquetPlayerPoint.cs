using MatchApi.Domain.Common;

namespace MatchApi.Domain.Entities;

// Doubles: points scored by one player in one game (table dbo.RacquetPlayerPoints).
public class RacquetPlayerPoint : BaseEntity
{
    public Guid RacquetMatchId { get; private set; }

    public Guid PlayerId { get; private set; }

    public int SetNumber { get; private set; }

    public int Points { get; private set; }

    public static RacquetPlayerPoint Create(Guid racquetMatchId, Guid playerId, int setNumber, int points) => new()
    {
        RacquetMatchId = racquetMatchId,
        PlayerId = playerId,
        SetNumber = setNumber,
        Points = points
    };

    public void SetPoints(int points)
    {
        if (Points == points)
            return;

        Points = points;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
