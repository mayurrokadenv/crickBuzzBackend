using MatchApi.Application.Features.RacquetMatches.Common;
using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Queries.GetRacquetMatches;

// Both filters are optional, e.g. Sport = "Pickleball", Status = "Live".
public record GetRacquetMatchesQuery(string? Sport, string? Status) : IRequest<IReadOnlyList<RacquetMatchDto>>;
