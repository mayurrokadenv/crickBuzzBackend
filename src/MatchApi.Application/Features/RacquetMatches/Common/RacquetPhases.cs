using MatchApi.Domain.Enums;

namespace MatchApi.Application.Features.RacquetMatches.Common;

// The frontend sends the game being played as phaseValue 2 / 3 / 5 (Set1 / Set2 / Set3).
// In the Fixtures table they are saved as FirstSet / SecondSet / ThirdSet.
public static class RacquetPhases
{
    public static readonly int[] PhaseValues = [2, 3, 5];

    public static MatchPhase ToMatchPhase(int phaseValue) => phaseValue switch
    {
        2 => MatchPhase.FirstSet,
        3 => MatchPhase.SecondSet,
        5 => MatchPhase.ThirdSet,
        _ => throw new InvalidOperationException("phaseValue must be 2 (Set1), 3 (Set2) or 5 (Set3).")
    };

    public static int ToPhaseValue(MatchPhase? phase) => phase switch
    {
        MatchPhase.SecondSet => 3,
        MatchPhase.ThirdSet => 5,
        _ => 2
    };

    public static string ToPhaseName(MatchPhase? phase) => phase switch
    {
        MatchPhase.SecondSet => "Set2",
        MatchPhase.ThirdSet => "Set3",
        _ => "Set1"
    };
}
