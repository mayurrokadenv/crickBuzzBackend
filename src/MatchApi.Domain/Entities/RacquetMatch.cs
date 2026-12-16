using MatchApi.Domain.Common;
using MatchApi.Domain.Enums;

namespace MatchApi.Domain.Entities;

// Live score of a Badminton / Pickleball fixture (table dbo.RacquetMatches).
// One row per fixture, plus 3 game rows (RacquetSets) and optional per-player points (RacquetPlayerPoints).
// Team A = fixture home team, Team B = fixture away team.
public class RacquetMatch : BaseEntity
{
    public Guid FixtureId { get; private set; }
    public Fixture Fixture { get; private set; } = null!;

    public ICollection<RacquetSet> Sets { get; private set; } = new List<RacquetSet>();

    // Doubles: points scored by each player in each game (singles do not send these).
    public ICollection<RacquetPlayerPoint> PlayerPoints { get; private set; } = new List<RacquetPlayerPoint>();

    public static RacquetMatch Create(Fixture fixture)
    {
        var rules = RulesFor(fixture);

        var match = new RacquetMatch
        {
            FixtureId = fixture.Id,
            Fixture = fixture
        };

        for (var setNumber = 1; setNumber <= rules.BestOfGames; setNumber++)
        {
            match.Sets.Add(RacquetSet.Create(match.Id, setNumber));
        }

        return match;
    }

    // ---------- Read-only values worked out from the scores (not stored) ----------

    public DateTime Version => DateTime.SpecifyKind(UpdatedAtUtc ?? CreatedAtUtc, DateTimeKind.Utc);

    public void MarkUpdated()
    {
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now > Version ? now : Version.AddTicks(1);
    }

    public RallyScoringRules Rules => RulesFor(Fixture);

    public int GamesWonA => Sets.Count(s => Rules.IsGameWon(s.TeamA, s.TeamB));
    public int GamesWonB => Sets.Count(s => Rules.IsGameWon(s.TeamB, s.TeamA));

    public bool IsMatchDecided => GamesWonA >= Rules.GamesToWin || GamesWonB >= Rules.GamesToWin;

    public Guid? WinnerTeamId =>
        GamesWonA >= Rules.GamesToWin ? Fixture.HomeTeamId :
        GamesWonB >= Rules.GamesToWin ? Fixture.AwayTeamId :
        null;

    // The game being played now: the first game nobody has won yet.
    // Once the match is decided it stays on the last game that was played.
    public int CurrentSet
    {
        get
        {
            var sets = Sets.OrderBy(s => s.SetNumber).ToList();

            if (IsMatchDecided)
                return sets.Last(s => s.TeamA > 0 || s.TeamB > 0).SetNumber;

            var notFinished = sets.FirstOrDefault(s =>
                !Rules.IsGameWon(s.TeamA, s.TeamB) && !Rules.IsGameWon(s.TeamB, s.TeamA));

            return notFinished?.SetNumber ?? sets.Last().SetNumber;
        }
    }

    // Points can be added only when the fixture is Live and its phase (Set 1/2/3) is the current game.
    public bool IsLive =>
        Fixture.Status == MatchStatus.Live &&
        !IsMatchDecided &&
        SetNumberFor(Fixture.Phase) == CurrentSet;

    // FirstSet -> 1, SecondSet -> 2, ThirdSet -> 3, anything else -> null.
    public static int? SetNumberFor(MatchPhase? phase) => phase switch
    {
        MatchPhase.FirstSet => 1,
        MatchPhase.SecondSet => 2,
        MatchPhase.ThirdSet => 3,
        _ => null
    };

    // ---------- Changing the score ----------

    // Used when the record is first created (POST): any score that follows the rules is accepted,
    // so scores already kept in the browser can be moved to the server.
    public void SetInitialScores(IReadOnlyList<SetScore> scores)
    {
        EnsureScoresFollowRules(scores);
        ApplyScores(scores);
    }

    // Used on every later save (PUT). Only the current game may change, only while it is live,
    // and a score can never go down (that would mean the request is older than the saved data).
    public void UpdateScores(IReadOnlyList<SetScore> scores)
    {
        EnsureScoresFollowRules(scores);

        var changed = scores
            .Where(s => s.TeamA != GetSet(s.SetNumber).TeamA || s.TeamB != GetSet(s.SetNumber).TeamB)
            .ToList();

        if (changed.Count == 0)
            return; // only status/phase changed

        if (changed.Any(s => s.TeamA < GetSet(s.SetNumber).TeamA || s.TeamB < GetSet(s.SetNumber).TeamB))
            throw new ConflictException("The score sent is older than the saved score. Reload the match and try again.");

        if (IsMatchDecided)
            throw new InvalidOperationException("This match is already decided. No more points can be added.");

        var currentSet = CurrentSet;

        if (changed.Any(s => s.SetNumber != currentSet))
            throw new InvalidOperationException($"Only game {currentSet} can be scored now.");

        if (!IsLive)
            throw new InvalidOperationException(
                $"Game {currentSet} is not live. Set the fixture status to Live and the phase to Set {currentSet} first.");

        ApplyScores(scores);
    }

    // Doubles: replaces the per-player points. A team's players together can never have
    // more points in a game than the team score of that game.
    public void SetPlayerPoints(IReadOnlyList<PlayerSetPoints> points)
    {
        foreach (var set in Sets)
        {
            var teamAPoints = points.Where(p => p.IsTeamA && p.SetNumber == set.SetNumber).Sum(p => p.Points);
            var teamBPoints = points.Where(p => !p.IsTeamA && p.SetNumber == set.SetNumber).Sum(p => p.Points);

            if (teamAPoints > set.TeamA || teamBPoints > set.TeamB)
                throw new InvalidOperationException(
                    $"Player points in game {set.SetNumber} are more than the team score ({set.TeamA}-{set.TeamB}).");
        }

        // Update the rows we already have, add new ones, remove the ones no longer sent.
        foreach (var point in points)
        {
            var saved = PlayerPoints.FirstOrDefault(p => p.PlayerId == point.PlayerId && p.SetNumber == point.SetNumber);

            if (saved is null)
                PlayerPoints.Add(RacquetPlayerPoint.Create(Id, point.PlayerId, point.SetNumber, point.Points));
            else
                saved.SetPoints(point.Points);
        }

        var removed = PlayerPoints
            .Where(saved => !points.Any(p => p.PlayerId == saved.PlayerId && p.SetNumber == saved.SetNumber))
            .ToList();

        foreach (var row in removed)
        {
            PlayerPoints.Remove(row);
        }

    }

    // ---------- Helpers ----------

    private static RallyScoringRules RulesFor(Fixture fixture) =>
        RallyScoringRules.ForSport(fixture.Sport?.Name)
        ?? throw new InvalidOperationException("Live score is only available for Badminton and Pickleball fixtures.");

    private RacquetSet GetSet(int setNumber) =>
        Sets.FirstOrDefault(s => s.SetNumber == setNumber)
        ?? throw new InvalidOperationException($"Game {setNumber} does not exist.");

    private void ApplyScores(IReadOnlyList<SetScore> scores)
    {
        foreach (var score in scores)
        {
            GetSet(score.SetNumber).SetScore(score.TeamA, score.TeamB);
        }

    }

    // Checks the whole score sheet: every game score is possible, a game starts only after the
    // previous one is won, and no game is played after the match is decided.
    private void EnsureScoresFollowRules(IReadOnlyList<SetScore> scores)
    {
        var rules = Rules;
        var winsA = 0;
        var winsB = 0;
        var gameCanStart = true;

        foreach (var score in scores.OrderBy(s => s.SetNumber))
        {
            if (!rules.IsValidGameScore(score.TeamA, score.TeamB))
                throw new InvalidOperationException(
                    $"Game {score.SetNumber} score {score.TeamA}-{score.TeamB} is not possible in {rules.SportName}.");

            var hasPoints = score.TeamA > 0 || score.TeamB > 0;
            if (hasPoints && !gameCanStart)
                throw new InvalidOperationException(
                    $"Game {score.SetNumber} cannot have points: the previous game is not finished or the match is already decided.");

            var teamAWon = rules.IsGameWon(score.TeamA, score.TeamB);
            var teamBWon = rules.IsGameWon(score.TeamB, score.TeamA);
            if (teamAWon) winsA++;
            if (teamBWon) winsB++;

            gameCanStart = (teamAWon || teamBWon) && winsA < rules.GamesToWin && winsB < rules.GamesToWin;
        }
    }
}

// Score of one game sent by the frontend.
public record SetScore(int SetNumber, int TeamA, int TeamB);

// Points of one player in one game (doubles). IsTeamA = player belongs to the home team.
public record PlayerSetPoints(Guid PlayerId, bool IsTeamA, int SetNumber, int Points);
