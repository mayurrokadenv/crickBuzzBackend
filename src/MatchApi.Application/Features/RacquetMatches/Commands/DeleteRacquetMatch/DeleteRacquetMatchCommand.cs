using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Commands.DeleteRacquetMatch;

public record DeleteRacquetMatchCommand(Guid FixtureId) : IRequest;
