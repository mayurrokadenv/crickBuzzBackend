using MatchApi.Application.Common.Interfaces;
using MatchApi.Application.Features.SeriesManagement;
using MatchApi.Domain.Common;
using MatchApi.Domain.DTOs;
using MatchApi.Domain.Entities;
using MatchApi.Domain.Enums;
using MediatR;
using DomainFixture = MatchApi.Domain.Entities.Fixture;

namespace MatchApi.Application.Features.Fixtures.Commands.CreateFixture;

public class CreateFixtureCommandHandler : IRequestHandler<CreateFixtureCommand, CreateFixtureResponse>
{
    private readonly ITeamRepository _teamRepository;
    private readonly IFixtureRepository _fixtureRepository;
    private readonly ISeriesRepository _seriesRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFixtureBroadcaster _fixtureBroadcaster;

    public CreateFixtureCommandHandler(
        ITeamRepository teamRepository,
        IFixtureRepository fixtureRepository,
        ISeriesRepository seriesRepository,
        IUnitOfWork unitOfWork, IFixtureBroadcaster fixtureBroadcaster)
    {
        _teamRepository = teamRepository;
        _fixtureRepository = fixtureRepository;
        _seriesRepository = seriesRepository;
        _unitOfWork = unitOfWork;
        _fixtureBroadcaster = fixtureBroadcaster;
    }

    public async Task<CreateFixtureResponse> Handle(CreateFixtureCommand request, CancellationToken cancellationToken)
    {
        var homeTeam = await _teamRepository.GetByIdAsync(request.HomeTeamId, cancellationToken)
            ?? throw new InvalidOperationException("Home team not found.");

        var awayTeam = await _teamRepository.GetByIdAsync(request.AwayTeamId, cancellationToken)
            ?? throw new InvalidOperationException("Away team not found.");

        if (homeTeam.Id == awayTeam.Id)
            throw new InvalidOperationException("Select two different teams.");

        if (request.SeriesId is Guid seriesId)
        {
            var series = await _seriesRepository.GetSeriesByIdAsync(seriesId, cancellationToken)
                ?? throw new InvalidOperationException("The selected series could not be found.");

            var bracket = SeriesBracket.Read(series);
            if (bracket?.IsComplete == true)
                throw new ConflictException("The series is complete. Its teams and schedule are locked.");

            var selectedTeams = new[] { homeTeam, awayTeam };
            if (selectedTeams.Any(team => team.SportId != series.SportId))
                throw new InvalidOperationException("Both teams must play the series sport.");
            if (series.Format is not null && selectedTeams.Any(team => team.Format != series.Format))
                throw new InvalidOperationException("Both teams must match the series format.");

            var newTeams = selectedTeams.Where(team => series.SeriesTeams.All(member => member.TeamId != team.Id)).ToArray();
            if (newTeams.Length > 0)
            {
                if (series.Fixtures.Any(fixture => fixture.Status is MatchStatus.Live or MatchStatus.Completed))
                    throw new ConflictException("Teams cannot be added after the series has started.");

                foreach (var team in newTeams)
                {
                    series.SeriesTeams.Add(new SeriesTeam
                    {
                        SeriesId = series.Id,
                        Id = Guid.Empty,
                        SeriesName = series.Name,
                        TeamId = team.Id,
                        Team = team,
                    });
                }

                if (series.StartDate.HasValue && series.EndDate.HasValue)
                {
                    foreach (var previous in series.Fixtures.Where(fixture => fixture.BracketRound.HasValue).ToArray())
                    {
                        series.Fixtures.Remove(previous);
                        _fixtureRepository.Delete(previous);
                    }

                    var teams = selectedTeams.Concat(series.SeriesTeams
                        .Where(member => selectedTeams.All(team => team.Id != member.TeamId))
                        .Select(member => member.Team)
                        .OrderBy(team => team.Id)).ToArray();
                    SeriesBracket.Initialize(series, teams);
                    var rebuiltFixtures = series.Fixtures.Where(fixture => fixture.BracketRound.HasValue).ToArray();
                    foreach (var rebuilt in rebuiltFixtures)
                        await _fixtureRepository.AddAsync(rebuilt, cancellationToken);

                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    var teamsById = teams.ToDictionary(team => team.Id);
                    foreach (var rebuilt in rebuiltFixtures)
                        await BroadcastAsync(rebuilt, teamsById[rebuilt.HomeTeamId], teamsById[rebuilt.AwayTeamId], cancellationToken);

                    var first = rebuiltFixtures.Single(fixture =>
                        fixture.HomeTeamId == homeTeam.Id && fixture.AwayTeamId == awayTeam.Id);
                    return ToResponse(first, homeTeam, awayTeam);
                }

                series.BracketRevision = Guid.NewGuid();
            }
            else if (bracket is not null)
            {
                var existing = series.Fixtures.FirstOrDefault(item => item.BracketRound.HasValue &&
                    item.HomeTeamId == homeTeam.Id && item.AwayTeamId == awayTeam.Id);
                if (existing is not null)
                    return ToResponse(existing, homeTeam, awayTeam);

                throw new ConflictException("These teams are already enrolled. Their matches are scheduled by the series bracket.");
            }
        }

        if (request.ScheduledAtUtc <= DateTime.UtcNow)
            throw new InvalidOperationException("Scheduled date must be in the future.");

        var fixture = DomainFixture.Create(homeTeam, awayTeam, request.ScheduledAtUtc, request.TotalOvers, request.SeriesId);

        await _fixtureRepository.AddAsync(fixture, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await BroadcastAsync(fixture, homeTeam, awayTeam, cancellationToken);
        return ToResponse(fixture, homeTeam, awayTeam);
    }

    private Task BroadcastAsync(DomainFixture fixture, Team homeTeam, Team awayTeam, CancellationToken cancellationToken)
    {
        return _fixtureBroadcaster.BroadcastFixtureCreatedAsync(new FixtureCreatedSignalRDto(
            fixture.Id,
            homeTeam.Id,
            homeTeam.Name,
            awayTeam.Id,
            awayTeam.Name,
            fixture.SportId,
            fixture.SeriesId,
            fixture.ScheduledAtUtc,
            fixture.Status.ToString()), cancellationToken);
    }

    private static CreateFixtureResponse ToResponse(DomainFixture fixture, Team homeTeam, Team awayTeam) =>
        new(
            fixture.Id,
            homeTeam.Id,
            homeTeam.Name,
            awayTeam.Id,
            awayTeam.Name,
            fixture.SportId,
            fixture.ScheduledAtUtc,
            fixture.Status.ToString());
}
