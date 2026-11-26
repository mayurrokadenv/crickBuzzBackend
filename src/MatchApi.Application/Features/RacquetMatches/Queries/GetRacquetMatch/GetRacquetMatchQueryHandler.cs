using MatchApi.Application.Common.Interfaces;
using MatchApi.Application.Features.RacquetMatches.Common;
using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Queries.GetRacquetMatch;

public class GetRacquetMatchQueryHandler : IRequestHandler<GetRacquetMatchQuery, RacquetMatchDto>
{
    private readonly IRacquetMatchRepository _racquetMatchRepository;

    public GetRacquetMatchQueryHandler(IRacquetMatchRepository racquetMatchRepository)
    {
        _racquetMatchRepository = racquetMatchRepository;
    }

    public async Task<RacquetMatchDto> Handle(GetRacquetMatchQuery request, CancellationToken cancellationToken)
    {
        // 404 tells the frontend to create the record with POST.
        var match = await _racquetMatchRepository.GetByFixtureIdAsync(request.FixtureId, cancellationToken)
            ?? throw new KeyNotFoundException("Racquet match not found for this fixture.");

        return RacquetMatchMapper.Map(match);
    }
}
