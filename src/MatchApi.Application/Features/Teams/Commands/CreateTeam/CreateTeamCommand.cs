using MatchApi.Domain.DTOs;
using MediatR;

namespace MatchApi.Application.Features.Teams.Commands.CreateTeam;

public record CreateTeamCommand(
    string Name,
    Guid SportId,
    string ColorHex,
    string? Format = null) : IRequest<ResponseResult<string>>;
