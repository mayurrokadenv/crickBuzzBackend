using MatchApi.Application.Common.Interfaces;
using MatchApi.Application.Features.RacquetMatches.Common;
using MatchApi.Domain.Common;
using MatchApi.Domain.Entities;
using MediatR;
using MatchApi.Application.Features.SeriesManagement;

namespace MatchApi.Application.Features.RacquetMatches.Commands.CreateRacquetMatch;

public class CreateRacquetMatchCommandHandler : IRequestHandler<CreateRacquetMatchCommand, RacquetMatchDto>
{
    private readonly IRacquetMatchRepository _racquetMatchRepository;
    private readonly IFixtureRepository _fixtureRepository;
    private readonly IPlayerRepository _playerRepository;
    private readonly ISeriesRepository _seriesRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateRacquetMatchCommandHandler(
        IRacquetMatchRepository racquetMatchRepository,
        IFixtureRepository fixtureRepository,
        IPlayerRepository playerRepository,
        ISeriesRepository seriesRepository,
        IUnitOfWork unitOfWork)
    {
        _racquetMatchRepository = racquetMatchRepository;
        _fixtureRepository = fixtureRepository;
        _playerRepository = playerRepository;
        _seriesRepository = seriesRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<RacquetMatchDto> Handle(CreateRacquetMatchCommand request, CancellationToken cancellationToken)
    {
        var fixtureId = request.Match.FixtureId;

        // 1. Only one racquet match per fixture.
        var existing = await _racquetMatchRepository.GetByFixtureIdAsync(fixtureId, cancellationToken);
        if (existing is not null)
            throw new ConflictException("A racquet match already exists for this fixture. Use PUT to update it.");

        // 2. The fixture must exist (Create also checks it is Badminton or Pickleball).
        var fixture = await _fixtureRepository.GetByIdAsync(fixtureId, cancellationToken)
            ?? throw new KeyNotFoundException("Fixture not found.");

        var match = RacquetMatch.Create(fixture);

        // 3. Copy status, phase, scores and player points from the request.
        await RacquetMatchUpdater.ApplyAsync(match, request.Match, isNewMatch: true, _playerRepository, cancellationToken);

        await _racquetMatchRepository.AddAsync(match, cancellationToken);
        await SeriesBracket.AdvanceAsync(fixture, _seriesRepository, _fixtureRepository, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return RacquetMatchMapper.Map(match);
    }
}
