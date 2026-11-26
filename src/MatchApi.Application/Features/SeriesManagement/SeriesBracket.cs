using System.Text.Json;
using MatchApi.Application.Common.Interfaces;
using MatchApi.Domain.DTOs;
using MatchApi.Domain.Common;
using MatchApi.Domain.Entities;
using MatchApi.Domain.Enums;

namespace MatchApi.Application.Features.SeriesManagement;

public static class SeriesBracket
{
    public static SeriesBracketDto? Read(Series series) =>
        series.BracketJson is null ? null : JsonSerializer.Deserialize<SeriesBracketDto>(series.BracketJson);

    public static void Initialize(Series series, IReadOnlyList<Team> teams)
    {
        var bracket = new SeriesBracketDto((int)Math.Ceiling(Math.Log2(teams.Count)), []);
        AddRound(series, bracket, teams);
        Save(series, bracket);
    }

    public static async Task AdvanceAsync(Fixture fixture, ISeriesRepository repository, IFixtureRepository fixtureRepository, CancellationToken cancellationToken)
    {
        if (fixture.BracketRound is null || fixture.SeriesId is not Guid seriesId || fixture.Status != MatchStatus.Completed)
            return;

        if (fixture.WinningTeamId is null)
            throw new InvalidOperationException("Complete the match with a winning team before advancing the bracket.");

        var series = await repository.GetSeriesByIdAsync(seriesId, cancellationToken)
            ?? throw new InvalidOperationException("The fixture series could not be found.");
        var bracket = Read(series);
        var round = bracket?.Rounds.LastOrDefault();
        if (bracket is null || bracket.IsComplete || round is null || !round.FixtureIds.Contains(fixture.Id))
            return;

        var fixtures = series.Fixtures.ToDictionary(item => item.Id);
        var roundFixtures = round.FixtureIds.Select(id => fixtures[id]).ToArray();
        if (roundFixtures.All(item => item.Status == MatchStatus.Completed && item.WinningTeamId.HasValue))
        {
            var advancingIds = roundFixtures.Select(item => item.WinningTeamId!.Value).Concat(round.ByeTeamIds).ToArray();
            if (advancingIds.Length == 1)
            {
                bracket = bracket with { ChampionTeamId = advancingIds[0], IsComplete = true };
            }
            else
            {
                var teams = series.SeriesTeams.ToDictionary(item => item.TeamId, item => item.Team);
                var nextRound = AddRound(series, bracket, advancingIds.Select(id => teams[id]).ToArray());
                foreach (var nextFixture in nextRound)
                    await fixtureRepository.AddAsync(nextFixture, cancellationToken);
            }
        }

        // Even partial round results participate in optimistic concurrency.
        Save(series, bracket);
    }

    private static List<Fixture> AddRound(Series series, SeriesBracketDto bracket, IReadOnlyList<Team> teams)
    {
        var roundNumber = bracket.Rounds.Count + 1;
        var matchCount = teams.Count - (1 << ((int)Math.Ceiling(Math.Log2(teams.Count)) - 1));
        var name = teams.Count == 2 ? "Final" : roundNumber == 1 ? "Round 1" : teams.Count switch
        {
            4 => "Semi-finals",
            8 => "Quarter-finals",
            _ => $"Round of {teams.Count}"
        };

        var sportName = series.Sport.Name;
        var isCricket = string.Equals(sportName, "Cricket", StringComparison.OrdinalIgnoreCase);
        var phase = RallyScoringRules.ForSport(sportName) is not null ? MatchPhase.FirstSet
            : isCricket ? MatchPhase.FirstInnings : MatchPhase.FirstHalf;
        var start = series.StartDate!.Value;
        var end = series.EndDate!.Value;
        var dayOffset = bracket.TotalRounds == 1 ? end.DayNumber - start.DayNumber :
            (int)((long)(end.DayNumber - start.DayNumber) * (roundNumber - 1) / (bracket.TotalRounds - 1));
        var scheduled = start.AddDays(dayOffset).ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc);
        var fixtures = new List<Fixture>(matchCount);
        for (var index = 0; index < matchCount; index++)
        {
            var fixture = Fixture.Create(teams[index * 2], teams[index * 2 + 1],
                scheduled.AddHours(index * 2L), isCricket ? "20" : null, series.Id);
            fixture.Phase = phase;
            fixture.BracketRound = roundNumber;
            series.Fixtures.Add(fixture);
            fixtures.Add(fixture);
        }

        bracket.Rounds.Add(new SeriesBracketRoundDto(roundNumber, name, fixtures.Select(fixture => fixture.Id).ToArray(),
            teams.Skip(matchCount * 2).Select(team => team.Id).ToArray()));
        return fixtures;
    }

    private static void Save(Series series, SeriesBracketDto bracket)
    {
        series.BracketJson = JsonSerializer.Serialize(bracket);
        series.BracketRevision = Guid.NewGuid();
    }
}