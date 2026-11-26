using MatchApi.Domain.Entities;

namespace MatchApi.Application.Features.RacquetMatches.Common;

// Response of every /api/racquet-matches call (same shape the frontend keeps in local storage today).
public record RacquetMatchDto(
    Guid FixtureId,
    string Sport,
    RacquetFixtureDto Fixture,
    RacquetScoreDto Score,
    DateTime Version);

public record RacquetFixtureDto(
    string Status,
    string Phase,
    int StatusValue,
    int PhaseValue,
    DateTime ScheduledAtUtc,
    Guid? BattingTeamId,
    Guid SportId,
    Guid HomeTeamId,
    Guid AwayTeamId,
    string HomeTeamName,
    string AwayTeamName,
    Guid? WinningTeamId);

// PlayerPoints (doubles): { "<playerId>": { "1": 5, "2": 3 } } = points per player per game.
public record RacquetScoreDto(
    int CurrentSet,
    bool IsLive,
    IReadOnlyList<RacquetSetDto> Sets,
    Dictionary<Guid, Dictionary<int, int>> PlayerPoints,
    int GamesWonA,
    int GamesWonB,
    bool IsMatchComplete);

public record RacquetSetDto(int SetNumber, int TeamA, int TeamB);

public static class RacquetMatchMapper
{
    public static RacquetMatchDto Map(RacquetMatch match)
    {
        var fixture = match.Fixture;

        var fixtureDto = new RacquetFixtureDto(
            fixture.Status.ToString(),
            RacquetPhases.ToPhaseName(fixture.Phase),
            (int)fixture.Status,
            RacquetPhases.ToPhaseValue(fixture.Phase),
            DateTime.SpecifyKind(fixture.ScheduledAtUtc, DateTimeKind.Utc),
            fixture.BattingTeamId,
            fixture.SportId,
            fixture.HomeTeamId,
            fixture.AwayTeamId,
            fixture.HomeTeam?.Name ?? string.Empty,
            fixture.AwayTeam?.Name ?? string.Empty,
            fixture.WinningTeamId);

        var sets = match.Sets
            .OrderBy(s => s.SetNumber)
            .Select(s => new RacquetSetDto(s.SetNumber, s.TeamA, s.TeamB))
            .ToList();

        var playerPoints = match.PlayerPoints
            .GroupBy(p => p.PlayerId)
            .ToDictionary(
                player => player.Key,
                player => player.ToDictionary(p => p.SetNumber, p => p.Points));

        var scoreDto = new RacquetScoreDto(
            RacquetMatch.SetNumberFor(fixture.Phase) ?? match.CurrentSet,
            match.IsLive,
            sets,
            playerPoints,
            match.GamesWonA,
            match.GamesWonB,
            match.IsMatchDecided);

        return new RacquetMatchDto(fixture.Id, match.Rules.SportName, fixtureDto, scoreDto, match.Version);
    }
}
