using MatchApi.Domain.Entities;

namespace MatchApi.Application.Common.Interfaces;

public interface IRacquetMatchRepository
{
    Task AddAsync(RacquetMatch racquetMatch, CancellationToken cancellationToken);

    // Loads the match with its fixture (sport, teams), games and player points. Tracked, so it can be updated.
    Task<RacquetMatch?> GetByFixtureIdAsync(Guid fixtureId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RacquetMatch>> GetAllAsync(CancellationToken cancellationToken);

    void Delete(RacquetMatch racquetMatch);
}
