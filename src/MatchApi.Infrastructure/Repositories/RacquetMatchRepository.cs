using MatchApi.Application.Common.Interfaces;
using MatchApi.Domain.Entities;
using MatchApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MatchApi.Infrastructure.Repositories;

public class RacquetMatchRepository : IRacquetMatchRepository
{
    private readonly ApplicationDbContext _context;

    public RacquetMatchRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(RacquetMatch racquetMatch, CancellationToken cancellationToken)
    {
        await _context.RacquetMatches.AddAsync(racquetMatch, cancellationToken);
    }

    public Task<RacquetMatch?> GetByFixtureIdAsync(Guid fixtureId, CancellationToken cancellationToken)
    {
        return WithDetails(_context.RacquetMatches)
            .FirstOrDefaultAsync(m => m.FixtureId == fixtureId, cancellationToken);
    }

    public async Task<IReadOnlyList<RacquetMatch>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await WithDetails(_context.RacquetMatches.AsNoTracking())
            .OrderByDescending(m => m.Fixture.ScheduledAtUtc)
            .ToListAsync(cancellationToken);
    }

    public void Delete(RacquetMatch racquetMatch)
    {
        _context.RacquetMatches.Remove(racquetMatch);
    }

    private static IQueryable<RacquetMatch> WithDetails(IQueryable<RacquetMatch> query) =>
        query
            .Include(m => m.Fixture).ThenInclude(f => f.Sport)
            .Include(m => m.Fixture).ThenInclude(f => f.HomeTeam)
            .Include(m => m.Fixture).ThenInclude(f => f.AwayTeam)
            .Include(m => m.Sets)
            .Include(m => m.PlayerPoints)
            .AsSplitQuery();
}
