using MatchApi.Application.Common.Interfaces;
using MediatR;

namespace MatchApi.Application.Features.SeriesManagement.Commands.DeleteSeries;

public class DeleteSeriesCommandHandler
    : IRequestHandler<DeleteSeriesCommand>
{
    private readonly ISeriesRepository _seriesRepository;
    private readonly IFixtureRepository _fixtureRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteSeriesCommandHandler(
        ISeriesRepository seriesRepository,
        IFixtureRepository fixtureRepository,
        IUnitOfWork unitOfWork)
    {
        _seriesRepository = seriesRepository;
        _fixtureRepository = fixtureRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        DeleteSeriesCommand request,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetSeriesByIdAsync(
            request.SeriesId,
            cancellationToken);

        if (series is null)
            throw new InvalidOperationException("Series not found.");

        foreach (var fixture in series.Fixtures.Where(fixture => fixture.BracketRound is not null).ToArray())
            _fixtureRepository.Delete(fixture);

        _seriesRepository.Delete(series);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}