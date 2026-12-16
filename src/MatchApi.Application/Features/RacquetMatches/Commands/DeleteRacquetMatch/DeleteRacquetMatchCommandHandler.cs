using MatchApi.Application.Common.Interfaces;
using MediatR;

namespace MatchApi.Application.Features.RacquetMatches.Commands.DeleteRacquetMatch;

// Deletes the scores of a fixture. Safe to call when nothing is saved (the fixture itself is not deleted).
public class DeleteRacquetMatchCommandHandler : IRequestHandler<DeleteRacquetMatchCommand>
{
    private readonly IRacquetMatchRepository _racquetMatchRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteRacquetMatchCommandHandler(IRacquetMatchRepository racquetMatchRepository, IUnitOfWork unitOfWork)
    {
        _racquetMatchRepository = racquetMatchRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteRacquetMatchCommand request, CancellationToken cancellationToken)
    {
        var match = await _racquetMatchRepository.GetByFixtureIdAsync(request.FixtureId, cancellationToken);
        if (match is null)
            return;

        if (match.Fixture.BracketRound is not null && match.Fixture.Status == MatchApi.Domain.Enums.MatchStatus.Completed)
            throw new MatchApi.Domain.Common.ConflictException("A completed bracket result cannot be deleted independently.");

        _racquetMatchRepository.Delete(match);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
