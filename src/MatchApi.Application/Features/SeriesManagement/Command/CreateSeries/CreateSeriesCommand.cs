using MediatR;

namespace MatchApi.Application.Features.SeriesManagement.Commands.CreateSeries;

public record CreateSeriesCommand(
    string Name,
    Guid SportId,
    List<Guid> TeamIds,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    string? Venue = null,
    string? Format = null
) : IRequest<Guid>;