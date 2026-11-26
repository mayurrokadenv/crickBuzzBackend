using MatchApi.Application.Common.Interfaces;
using MatchApi.Application.Features.RacquetMatches.Common;
using MatchApi.Domain.Common;
using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Queries.GetRacquetMatches;

public class GetRacquetMatchesQueryHandler : IRequestHandler<GetRacquetMatchesQuery, IReadOnlyList<RacquetMatchDto>>
{
    private readonly IRacquetMatchRepository _racquetMatchRepository;

    public GetRacquetMatchesQueryHandler(IRacquetMatchRepository racquetMatchRepository)
    {
        _racquetMatchRepository = racquetMatchRepository;
    }

    public async Task<IReadOnlyList<RacquetMatchDto>> Handle(GetRacquetMatchesQuery request, CancellationToken cancellationToken)
    {
        var matches = await _racquetMatchRepository.GetAllAsync(cancellationToken);
        IEnumerable<Domain.Entities.RacquetMatch> filtered = matches;

        if (!string.IsNullOrWhiteSpace(request.Sport))
        {
            var rules = RallyScoringRules.ForSport(request.Sport);
            filtered = filtered.Where(m => m.Rules == rules);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            filtered = filtered.Where(m =>
                string.Equals(m.Fixture.Status.ToString(), request.Status.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        return filtered.Select(RacquetMatchMapper.Map).ToList();
    }
}
