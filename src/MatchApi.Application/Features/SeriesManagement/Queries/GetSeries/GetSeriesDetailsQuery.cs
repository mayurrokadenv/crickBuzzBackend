using MatchApi.Application.Common.Interfaces;
using MatchApi.Domain.DTOs;
using MatchApi.Domain.Enums;
using MediatR;

namespace MatchApi.Application.Features.SeriesManagement.Queries.GetSeries;

public record GetSeriesDetailsQuery(Guid SeriesId) : IRequest<SeriesDetailsDto>;

public record SeriesDetailsDto(SeriesDto Series, IReadOnlyList<SeriesTeamDetailsDto> Teams,
    IReadOnlyList<SeriesFixtureDto> Fixtures);

public record SeriesTeamDetailsDto(Guid TeamId, string TeamName, string Color, string? Format,
    IReadOnlyList<SeriesPlayerDto> Players, string Status, int Played);

public record SeriesPlayerDto(Guid PlayerId, string PlayerName, Guid RoleId, string? Role);

public record SeriesFixtureDto(Guid Id, Guid SeriesId, int? BracketRound, string? BracketRoundName,
    Guid SportId, string Sport, Guid HomeTeamId, string HomeTeamName, Guid AwayTeamId, string AwayTeamName,
    DateTime ScheduledAtUtc, string Status, string? Phase, Guid? WinningTeamId, Guid? BattingTeamId,
    int HomeScore, int AwayScore, int? HomeWickets, int? AwayWickets, string? HomeOvers, string? AwayOvers,
    string? TotalOvers);

public class GetSeriesDetailsQueryHandler(ISeriesRepository repository)
    : IRequestHandler<GetSeriesDetailsQuery, SeriesDetailsDto>
{
    public async Task<SeriesDetailsDto> Handle(GetSeriesDetailsQuery request, CancellationToken cancellationToken)
    {
        var entity = await repository.GetSeriesByIdAsync(request.SeriesId, cancellationToken)
            ?? throw new KeyNotFoundException("Series not found.");
        var series = GetSeriesQueryHandler.Map(entity);
        var rounds = series.Bracket?.Rounds.ToDictionary(round => round.RoundNumber, round => round.Name);
        var byeTeams = series.Bracket?.Rounds.SelectMany(round => round.ByeTeamIds).ToHashSet();
        var fixtures = entity.Fixtures.OrderBy(fixture => fixture.ScheduledAtUtc).ToArray();

        var teams = entity.SeriesTeams.Select(entry =>
        {
            var team = entry.Team;
            var matches = fixtures.Where(f => f.HomeTeamId == team.Id || f.AwayTeamId == team.Id).ToArray();
            var played = matches.Count(f => f.Status == MatchStatus.Completed);
            var status = matches.Any(f => f.Status == MatchStatus.Live) ? "Live"
                : matches.Any(f => f.Status == MatchStatus.Scheduled) ? "Scheduled"
                : matches.LastOrDefault()?.Status.ToString() ?? (byeTeams?.Contains(team.Id) == true ? "Bye" : "Not Started");
            var players = team.Players.Select(player =>
                new SeriesPlayerDto(player.Id, player.Name, player.SportRoleId, player.SportRole?.RoleName)).ToArray();
            return new SeriesTeamDetailsDto(team.Id, team.Name, team.ColorHex, team.Format, players, status, played);
        }).ToArray();

        var fixtureDtos = fixtures.Select(f => new SeriesFixtureDto(f.Id, entity.Id, f.BracketRound,
            f.BracketRound is int round ? rounds?.GetValueOrDefault(round) : null,
            f.SportId, series.SportName, f.HomeTeamId, f.HomeTeam.Name, f.AwayTeamId, f.AwayTeam.Name,
            DateTime.SpecifyKind(f.ScheduledAtUtc, DateTimeKind.Utc), f.Status.ToString(),
            f.Phase?.ToString(), f.WinningTeamId, f.BattingTeamId, f.HomeScore.Runs, f.AwayScore.Runs,
            f.HomeScore.Wickets, f.AwayScore.Wickets, f.HomeScore.Overs, f.AwayScore.Overs, f.TotalOvers)).ToArray();

        return new SeriesDetailsDto(series, teams, fixtureDtos);
    }
}