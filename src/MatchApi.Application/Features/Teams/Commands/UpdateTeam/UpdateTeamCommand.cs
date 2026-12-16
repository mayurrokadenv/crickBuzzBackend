using MatchApi.Domain.DTOs;
using MediatR;
namespace MatchApi.Application.Features.Teams.Commands.UpdateTeam;
public record UpdateTeamCommand(
    Guid Id,
    string Name,
    Guid SportId,
    string ColorHex,
    string? Format = null
) : IRequest<ResponseResult<bool>>;
