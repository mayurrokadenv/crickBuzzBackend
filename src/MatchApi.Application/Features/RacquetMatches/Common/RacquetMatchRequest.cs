namespace MatchApi.Application.Features.RacquetMatches.Common;

// Body of POST and PUT /api/racquet-matches. The frontend sends the full resource
// (same shape as RacquetMatchDto); only the fields below are read; the rest
// (team names, scheduledAtUtc, currentSet, isLive, ...) come from the server.
public record RacquetMatchRequest(
    Guid FixtureId,
    string? Sport,
    RacquetFixtureRequest Fixture,
    RacquetScoreRequest Score,
    DateTime? Version = null);

// StatusValue: 0 Scheduled, 1 Live, 2 Completed, 3 Postponed, 4 Cancelled.
// PhaseValue:  2 Set1, 3 Set2, 5 Set3.
public record RacquetFixtureRequest(int StatusValue, int PhaseValue);

// PlayerPoints is optional (doubles only): { "<playerId>": { "1": 5, "2": 3 } }.
public record RacquetScoreRequest(
    List<RacquetSetDto> Sets,
    Dictionary<Guid, Dictionary<int, int>>? PlayerPoints);
