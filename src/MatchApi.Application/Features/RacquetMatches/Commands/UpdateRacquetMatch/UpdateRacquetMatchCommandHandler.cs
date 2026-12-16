using MatchApi.Application.Common.Interfaces;
using MatchApi.Application.Features.RacquetMatches.Common;
using MediatR;
using MatchApi.Application.Features.SeriesManagement;

namespace MatchApi.Application.Features.RacquetMatches.Commands.UpdateRacquetMatch;

public class UpdateRacquetMatchCommandHandler : IRequestHandler<UpdateRacquetMatchCommand, RacquetMatchDto>
{
    private readonly IRacquetMatchRepository _racquetMatchRepository;
    private readonly IPlayerRepository _playerRepository;
    private readonly ISeriesRepository _seriesRepository;
    private readonly IFixtureRepository _fixtureRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRacquetMatchCommandHandler(
        IRacquetMatchRepository racquetMatchRepository,
        IPlayerRepository playerRepository,
        ISeriesRepository seriesRepository,
        IFixtureRepository fixtureRepository,
        IUnitOfWork unitOfWork)
    {
        _racquetMatchRepository = racquetMatchRepository;
        _playerRepository = playerRepository;
        _seriesRepository = seriesRepository;
        _fixtureRepository = fixtureRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<RacquetMatchDto> Handle(UpdateRacquetMatchCommand request, CancellationToken cancellationToken)
    {
        var match = await _racquetMatchRepository.GetByFixtureIdAsync(request.FixtureId, cancellationToken)
            ?? throw new KeyNotFoundException("Racquet match not found for this fixture. Create it with POST first.");

        if (request.Match.Version != match.Version)
            throw new MatchApi.Domain.Common.ConflictException("The match version is missing or stale. Reload the match and try again.");

        // Status/phase change, point added in the current game, player points (doubles).
        await RacquetMatchUpdater.ApplyAsync(match, request.Match, isNewMatch: false, _playerRepository, cancellationToken);

        await SeriesBracket.AdvanceAsync(match.Fixture, _seriesRepository, _fixtureRepository, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return RacquetMatchMapper.Map(match);
    }
}
