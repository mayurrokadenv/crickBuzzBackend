using FluentValidation;
using MatchApi.Application.Features.RacquetMatches.Common;

namespace MatchApi.Application.Features.RacquetMatches.Commands.UpdateRacquetMatch;

public class UpdateRacquetMatchCommandValidator : AbstractValidator<UpdateRacquetMatchCommand>
{
    public UpdateRacquetMatchCommandValidator()
    {
        RuleFor(x => x.Match)
            .NotNull().WithMessage("Request body is required.")
            .SetValidator(new RacquetMatchRequestValidator());

        RuleFor(x => x.Match.FixtureId)
            .Equal(x => x.FixtureId)
            .WithMessage("fixtureId in the body must match the fixtureId in the URL.")
            .When(x => x.Match is not null);
    }
}
