using MatchApi.Application.Common.Interfaces;
using MatchApi.Application.Features.Fixtures.Common;
using MatchApi.Domain.DTOs;
using RallyScoringRules = MatchApi.Domain.Common.RallyScoringRules;
using MediatR;
using MatchApi.Domain.Enums;
using MatchApi.Application.Features.SeriesManagement;

namespace MatchApi.Application.Features.Fixtures.Commands.UpdateFixture;

public class UpdateFixtureCommandHandler
    : IRequestHandler<UpdateFixtureCommand, FixtureDto>
{
    private readonly IFixtureRepository _fixtureRepository;
    private readonly ISeriesRepository _seriesRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IScorecardRepository _scorecardRepository;
    private readonly IFixtureBroadcaster _fixtureBroadcaster;

    public UpdateFixtureCommandHandler(
        IFixtureRepository fixtureRepository,
        IUnitOfWork unitOfWork,
        ISeriesRepository seriesRepository,
        IScorecardRepository scorecardRepository, IFixtureBroadcaster fixtureBroadcaster)
    {
        _fixtureRepository = fixtureRepository;
        _unitOfWork = unitOfWork;
        _seriesRepository = seriesRepository;
        _scorecardRepository = scorecardRepository;
        _fixtureBroadcaster = fixtureBroadcaster;
    }

    public async Task<FixtureDto> Handle(
        UpdateFixtureCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Get Fixture
        var fixture = await _fixtureRepository.GetByIdAsync(
            request.FixtureId,
            cancellationToken)
            ?? throw new InvalidOperationException("Fixture not found.");

        var isSetSport = RallyScoringRules.ForSport(fixture.Sport?.Name) is not null;
        if (isSetSport && fixture.BracketRound is not null && (request.Status is not null || request.Phase is not null || request.WinningTeamId is not null))
            throw new InvalidOperationException("Update bracket fixture status and phase through the racquet match API.");

        // 2. Update Status
        if (request.Status is not null)
        {
            // Batting team is required for every sport except Badminton and Pickleball (played in sets).
            if (!isSetSport && request.BattingTeamId is null &&
                (fixture.BracketRound is null || fixture.Sport?.Name == "Cricket"))
            {
                throw new InvalidOperationException(
                    "Please select a batting team.");
            }

            var winner = request.WinningTeamId;
            if (fixture.BracketRound is not null && request.Status == MatchStatus.Completed)
            {
                if (fixture.Status == MatchStatus.Completed && winner is not null && winner != fixture.WinningTeamId)
                    throw new InvalidOperationException("A completed bracket result is final.");
                winner ??= fixture.WinningTeamId ?? (fixture.HomeScore.Runs.CompareTo(fixture.AwayScore.Runs) switch
                {
                    > 0 => fixture.HomeTeamId,
                    < 0 => fixture.AwayTeamId,
                    _ => null
                });
            }
            fixture.UpdateStatus(request.Status.Value, request.BattingTeamId, winner);
        }

        // 3. Update Phase
        if (request.Phase is not null)
        {
            fixture.SetPhase(request.Phase.Value);
        }

        if (request.Status == MatchStatus.Completed)
            await SeriesBracket.AdvanceAsync(fixture, _seriesRepository, _fixtureRepository, cancellationToken);

        // 4. Save Fixture changes
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var fixtureUpdatedDto = new FixtureUpdatedSignalRDto(
            fixture.Id,

            fixture.HomeTeamId,
            fixture.HomeTeam?.Name ?? string.Empty,

            fixture.AwayTeamId,
            fixture.AwayTeam?.Name ?? string.Empty,

            fixture.SportId,
            fixture.SeriesId,
            fixture.ScheduledAtUtc,

            fixture.Status.ToString(),
            fixture.Phase?.ToString(),

            fixture.BattingTeamId,
            fixture.WinningTeamId,

            fixture.HomeScore.Runs,
            fixture.HomeScore.Wickets ?? 0,
            fixture.HomeScore.Overs,

            fixture.AwayScore.Runs,
            fixture.AwayScore.Wickets ?? 0,
            fixture.AwayScore.Overs
        );

        await _fixtureBroadcaster.BroadcastFixtureUpdatedAsync(
            fixtureUpdatedDto,
            cancellationToken);

        // 5. GET ALL SCORECARDS FOR THIS FIXTURE
        var scorecards =
            await _scorecardRepository.GetByFixtureAsync(
                fixture.Id,
                cancellationToken);

        // 6. MAP SCORECARDS -> DTOs
        var scorecardDtos = scorecards
            .Select(s => new FixtureScorecardDto(
                s.Id,
                s.FixtureId,
                s.InningsNo,
                s.BattingTeamId,
                s.BowlingTeamId,

                s.BattingFigures
                    .Select(b => new BattingFigureDto(
                        b.Id,
                        b.PlayerId,
                        b.Player?.Name ?? string.Empty,
                        b.Runs,
                        b.Balls,
                        b.Fours,
                        b.Sixes,
                        b.StrikeRate,
                        b.Out))
                    .ToList(),

                s.BowlingFigures
                    .Select(b => new BowlingFigureDto(
                        b.Id,
                        b.PlayerId,
                        b.Player?.Name ?? string.Empty,
                        b.Overs,
                        b.Maidens,
                        b.Runs,
                        b.Wickets,
                        b.NoBalls,
                        b.Wides,
                        b.Economy))
                    .ToList()
            ))
            .ToList();

        var inningsScorecards = new InningsScorecardsDto(
            scorecardDtos.FirstOrDefault(s => s.InningsNo == 1),
            scorecardDtos.FirstOrDefault(s => s.InningsNo == 2)
        );

        // 7. RETURN COMPLETE FIXTURE RESPONSE
        return new FixtureDto(
            fixture.Id,

            fixture.HomeTeamId,
            fixture.HomeTeam?.Name ?? string.Empty,

            fixture.AwayTeamId,
            fixture.AwayTeam?.Name ?? string.Empty,

            fixture.Sport?.Name ?? string.Empty,

            fixture.ScheduledAtUtc,

            fixture.Status.ToString(),
            fixture.Phase?.ToString(),

            fixture.HomeScore.Runs,
            fixture.HomeScore.Wickets,
            fixture.HomeScore.Overs,

            fixture.AwayScore.Runs,
            fixture.AwayScore.Wickets,
            fixture.AwayScore.Overs,

            fixture.TotalOvers,

            fixture.SportId,
            fixture.BattingTeamId,
            fixture.SeriesId,
            fixture.WinningTeamId,
            inningsScorecards
        );
    }
}