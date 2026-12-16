using MatchApi.Application.Common.Interfaces;
using MatchApi.Domain.DTOs;
using MediatR;
using MatchApi.Domain.Entities;

namespace MatchApi.Application.Features.SeriesManagement.Queries.GetSeries;

public class GetSeriesQueryHandler
    : IRequestHandler<GetSeriesQuery, IReadOnlyList<SeriesDto>>
{
    private readonly ISeriesRepository _seriesRepository;

    public GetSeriesQueryHandler(
        ISeriesRepository seriesRepository)
    {
        _seriesRepository = seriesRepository;
    }

    public async Task<IReadOnlyList<SeriesDto>> Handle(
        GetSeriesQuery request,
        CancellationToken cancellationToken)
    {
        var series = (await _seriesRepository.GetAllAsync(
           cancellationToken))
           .OrderByDescending(s => s.CreatedAtUtc)
           .ToList();

        return series.Select(Map).ToList();
    }

    internal static SeriesDto Map(Series s) => new SeriesDto
            {
                Id = s.Id,
                Name = s.Name,
                SportId = s.SportId,
                SportName = s.Sport?.Name ?? string.Empty,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                Venue = s.Venue,
                Format = s.Format,
                Bracket = SeriesBracket.Read(s),

                Teams = s.SeriesTeams
                    .Select(st => new SeriesTeamDto
                    {
                        TeamId = st.TeamId,
                        TeamName = st.Team?.Name ?? string.Empty
                    })
                    .ToList()
            };
}