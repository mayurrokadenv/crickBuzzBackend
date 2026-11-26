using MatchApi.Application.Features.RacquetMatches.Common;
using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Commands.UpdateRacquetMatch;

// FixtureId comes from the route; Match is the full body.
public record UpdateRacquetMatchCommand(Guid FixtureId, RacquetMatchRequest Match) : IRequest<RacquetMatchDto>;
