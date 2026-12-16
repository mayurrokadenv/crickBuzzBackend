namespace MatchApi.Domain.Common;

// Scoring rules for sports played in games/sets with rally scoring (Badminton, Pickleball).
//   Badminton:  game to 21, win by 2, at 29-29 the next point wins (max 30), best of 3 games.
//   Pickleball: game to 11, win by 2, no maximum, best of 3 games.
public sealed record RallyScoringRules(
    string SportName,
    int PointsPerGame,
    int WinningMargin,
    int? MaxPoints,
    int BestOfGames)
{
    public static readonly RallyScoringRules Badminton = new("Badminton", 21, 2, 30, 3);
    public static readonly RallyScoringRules Pickleball = new("Pickleball", 11, 2, null, 3);

    // Best of 3 -> 2 games needed to win the match.
    public int GamesToWin => BestOfGames / 2 + 1;

    // Returns the rules for a sport name, or null when the sport is not Badminton/Pickleball
    // (e.g. Cricket, Football). The sport is spelled "Bedminton" in the database, so both spellings work.
    public static RallyScoringRules? ForSport(string? sportName) =>
        sportName?.Trim().ToLowerInvariant() switch
        {
            "badminton" or "bedminton" => Badminton,
            "pickleball" => Pickleball,
            _ => null
        };

    // True when "score" has won the game against "opponentScore".
    public bool IsGameWon(int score, int opponentScore) =>
        (score >= PointsPerGame && score - opponentScore >= WinningMargin) ||
        (MaxPoints is int max && score >= max);

    // True when a game score can really happen under these rules.
    // Badminton: 15-10, 21-19, 22-20, 30-29 are fine; 25-10 or 31-29 are not.
    public bool IsValidGameScore(int teamA, int teamB)
    {
        if (teamA < 0 || teamB < 0)
            return false;

        var high = Math.Max(teamA, teamB);
        var low = Math.Min(teamA, teamB);

        if (MaxPoints is int max && high > max)
            return false;

        // Nobody has won yet: the game is still being played.
        if (!IsGameWon(high, low))
            return true;

        // Won at the normal target, e.g. 21-15.
        if (high == PointsPerGame)
            return true;

        // Won at the hard maximum, e.g. 30-29 or 30-28.
        if (MaxPoints is int cap && high == cap)
            return low >= cap - WinningMargin;

        // Won after deuce: exactly the winning margin, e.g. 22-20 or 13-11.
        return high - low == WinningMargin;
    }
}
