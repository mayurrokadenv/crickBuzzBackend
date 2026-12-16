using FluentValidation;
using MatchApi.Application.Features.RacquetMatches.Common;

namespace MatchApi.Application.Features.RacquetMatches.Commands.CreateRacquetMatch;

public class CreateRacquetMatchCommandValidator : AbstractValidator<CreateRacquetMatchCommand>
{
    public CreateRacquetMatchCommandValidator()
    {
        RuleFor(x => x.Match)
            .NotNull().WithMessage("Request body is required.")
            .SetValidator(new RacquetMatchRequestValidator());
    }
}
