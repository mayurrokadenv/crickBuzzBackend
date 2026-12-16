using FluentValidation;
using MatchApi.Domain.Enums;

namespace MatchApi.Application.Features.RacquetMatches.Common;

// Checks the shape of the body. Sport rules (21/11 points, current game, live, ...) are checked in RacquetMatch.
public class RacquetMatchRequestValidator : AbstractValidator<RacquetMatchRequest>
{
    public RacquetMatchRequestValidator()
    {
        RuleFor(x => x.FixtureId)
            .NotEmpty().WithMessage("fixtureId is required.");

        RuleFor(x => x.Fixture)
            .NotNull().WithMessage("fixture is required.");

        RuleFor(x => x.Fixture.StatusValue)
            .Must(value => Enum.IsDefined(typeof(MatchStatus), value))
            .WithMessage("statusValue must be 0 (Scheduled), 1 (Live), 2 (Completed), 3 (Postponed) or 4 (Cancelled).")
            .When(x => x.Fixture is not null);

        RuleFor(x => x.Fixture.PhaseValue)
            .Must(value => RacquetPhases.PhaseValues.Contains(value))
            .WithMessage("phaseValue must be 2 (Set1), 3 (Set2) or 5 (Set3).")
            .When(x => x.Fixture is not null);

        RuleFor(x => x.Score)
            .NotNull().WithMessage("score is required.");

        RuleFor(x => x.Score.Sets)
            .Must(sets => sets is not null
                && sets.Count == 3
                && sets.Select(s => s.SetNumber).OrderBy(n => n).SequenceEqual([1, 2, 3]))
            .WithMessage("score.sets must contain exactly one entry for setNumber 1, 2 and 3.")
            .When(x => x.Score is not null);

        RuleForEach(x => x.Score.Sets)
            .Must(set => set.TeamA >= 0 && set.TeamB >= 0)
            .WithMessage("Scores cannot be negative.")
            .When(x => x.Score?.Sets is not null);

        RuleFor(x => x.Score.PlayerPoints)
            .Must(players => players!.Values.All(games =>
                games.All(game => game.Key is >= 1 and <= 3 && game.Value >= 0)))
            .WithMessage("playerPoints must use game numbers 1, 2 or 3 and points cannot be negative.")
            .When(x => x.Score?.PlayerPoints is not null);
    }
}
