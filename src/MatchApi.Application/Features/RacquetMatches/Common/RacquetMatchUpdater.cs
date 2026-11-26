using MatchApi.Application.Common.Interfaces;
using MatchApi.Domain.Common;
using MatchApi.Domain.Entities;
using MatchApi.Domain.Enums;

namespace MatchApi.Application.Features.RacquetMatches.Common;

// Shared by Create (POST) and Update (PUT): copies the request into the fixture and the racquet match.
public static class RacquetMatchUpdater
{
    public static async Task ApplyAsync(
        RacquetMatch match,
        RacquetMatchRequest request,
        bool isNewMatch,
        IPlayerRepository playerRepository,
        CancellationToken cancellationToken)
    {
        var fixture = match.Fixture;

        // 1. The sport in the body (if sent) must be the fixture's sport.
        if (!string.IsNullOrWhiteSpace(request.Sport) &&
            RallyScoringRules.ForSport(request.Sport) != match.Rules)
        {
            throw new InvalidOperationException(
                $"This fixture is {match.Rules.SportName}, not {request.Sport}.");
        }

        // 2. Status and phase are saved on the fixture itself, so fixture lists and live screens show the same values.
        var status = (MatchStatus)request.Fixture.StatusValue;
        if (status != MatchStatus.Completed)
            fixture.UpdateStatus(status);
        fixture.SetPhase(RacquetPhases.ToMatchPhase(request.Fixture.PhaseValue));

        // 3. Game scores.
        var scores = request.Score.Sets
            .Select(s => new SetScore(s.SetNumber, s.TeamA, s.TeamB))
            .ToList();

        if (isNewMatch)
            match.SetInitialScores(scores);
        else
            match.UpdateScores(scores);

        var phase = RacquetMatch.SetNumberFor(fixture.Phase)!.Value;
        if (status == MatchStatus.Live && phase > match.CurrentSet)
            throw new InvalidOperationException("Finish the current game before starting the next game.");

        var activeSet = scores.Single(set => set.SetNumber == phase);
        fixture.HomeScore.Apply(activeSet.TeamA - fixture.HomeScore.Runs, 0);
        fixture.AwayScore.Apply(activeSet.TeamB - fixture.AwayScore.Runs, 0);

        // 4. Doubles: points per player. Not sent for singles, so the saved values stay as they are.
        if (request.Score.PlayerPoints is not null)
        {
            var playerPoints = await ToPlayerPointsAsync(fixture, request.Score.PlayerPoints, playerRepository, cancellationToken);
            match.SetPlayerPoints(playerPoints);
        }

        // 5. Match decided (2 games won) -> remember the winning team on the fixture.
        if (status == MatchStatus.Completed && match.WinnerTeamId is null)
            throw new InvalidOperationException("A completed racquet match must have a winner.");

        fixture.UpdateStatus(status, winningTeamId: match.WinnerTeamId);
        match.MarkUpdated();
    }

    // Finds out which team each player belongs to (home = team A, away = team B).
    private static async Task<List<PlayerSetPoints>> ToPlayerPointsAsync(
        Fixture fixture,
        Dictionary<Guid, Dictionary<int, int>> playerPoints,
        IPlayerRepository playerRepository,
        CancellationToken cancellationToken)
    {
        var homePlayers = await playerRepository.GetPlayersByTeamIdAsync(fixture.HomeTeamId, cancellationToken);
        var awayPlayers = await playerRepository.GetPlayersByTeamIdAsync(fixture.AwayTeamId, cancellationToken);

        var result = new List<PlayerSetPoints>();

        foreach (var (playerId, games) in playerPoints)
        {
            var isHomePlayer = homePlayers.Any(p => p.Id == playerId);
            var isAwayPlayer = awayPlayers.Any(p => p.Id == playerId);

            if (!isHomePlayer && !isAwayPlayer)
            {
                throw new InvalidOperationException(
                    $"Player '{playerId}' is not part of {fixture.HomeTeam?.Name} or {fixture.AwayTeam?.Name}.");
            }

            foreach (var (setNumber, points) in games)
            {
                result.Add(new PlayerSetPoints(playerId, isHomePlayer, setNumber, points));
            }
        }

        return result;
    }
}
