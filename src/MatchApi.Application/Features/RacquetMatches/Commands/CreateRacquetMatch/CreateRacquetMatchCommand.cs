using MatchApi.Application.Features.RacquetMatches.Common;
using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Commands.CreateRacquetMatch;

public record CreateRacquetMatchCommand(RacquetMatchRequest Match) : IRequest<RacquetMatchDto>;
