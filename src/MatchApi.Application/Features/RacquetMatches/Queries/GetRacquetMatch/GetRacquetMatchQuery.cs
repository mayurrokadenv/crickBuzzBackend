using MatchApi.Application.Features.RacquetMatches.Common;
using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Queries.GetRacquetMatch;

public record GetRacquetMatchQuery(Guid FixtureId) : IRequest<RacquetMatchDto>;
