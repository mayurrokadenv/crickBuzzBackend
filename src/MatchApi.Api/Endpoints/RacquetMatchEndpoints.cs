using FluentValidation;
using MatchApi.Application.Features.RacquetMatches.Commands.CreateRacquetMatch;
using MatchApi.Application.Features.RacquetMatches.Commands.DeleteRacquetMatch;
using MatchApi.Application.Features.RacquetMatches.Commands.UpdateRacquetMatch;
using MatchApi.Application.Features.RacquetMatches.Common;
using MatchApi.Application.Features.RacquetMatches.Queries.GetRacquetMatch;
using MatchApi.Application.Features.RacquetMatches.Queries.GetRacquetMatches;
using MatchApi.Domain.Common;
using MediatR;

namespace MatchApi.Api.Endpoints;

// Badminton and Pickleball live score, one record per fixture (replaces the frontend's local storage).
// Cricket and Football keep using /api/fixtures as before.
public static class RacquetMatchEndpoints
{
    public static IEndpointRouteBuilder MapRacquetMatchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/racquet-matches")
            .WithTags("Racquet Matches (Badminton / Pickleball)");

        group.MapGet("/", GetRacquetMatches)
            .WithName("GetRacquetMatches")
            .WithSummary("Lists saved Badminton/Pickleball matches. Optional filters: ?sport=Pickleball&status=Live")
            .Produces<IReadOnlyList<RacquetMatchDto>>(StatusCodes.Status200OK);

        group.MapGet("/{fixtureId:guid}", GetRacquetMatch)
            .WithName("GetRacquetMatch")
            .WithSummary("Gets status, phase and the 3 game scores of a fixture. 404 = not created yet (call POST)")
            .Produces<RacquetMatchDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var writes = group.MapGroup("");
        if (!app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            writes.RequireAuthorization(policy => policy.RequireRole("Admin", "SuperAdmin"));
        }

        writes.MapPost("/", CreateRacquetMatch)
            .WithName("CreateRacquetMatch")
            .WithSummary("Creates the score record of an existing Badminton/Pickleball fixture")
            .Produces<RacquetMatchDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        writes.MapPut("/{fixtureId:guid}", UpdateRacquetMatch)
            .WithName("UpdateRacquetMatch")
            .WithSummary("Saves status, phase, game scores and player points (full resource). Only the live current game can get points")
            .Produces<RacquetMatchDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        writes.MapDelete("/{fixtureId:guid}", DeleteRacquetMatch)
            .WithName("DeleteRacquetMatch")
            .WithSummary("Deletes the saved scores of a fixture (204 even if nothing was saved)")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }

    private static Task<IResult> GetRacquetMatches(
        string? sport,
        string? status,
        ISender sender,
        CancellationToken cancellationToken) =>
        Run(cancellationToken, async () => Results.Ok(await sender.Send(new GetRacquetMatchesQuery(sport, status), cancellationToken)));

    private static Task<IResult> GetRacquetMatch(
        Guid fixtureId,
        ISender sender,
        CancellationToken cancellationToken) =>
        Run(cancellationToken, async () => Results.Ok(await sender.Send(new GetRacquetMatchQuery(fixtureId), cancellationToken)));

    private static Task<IResult> CreateRacquetMatch(
        RacquetMatchRequest request,
        ISender sender,
        CancellationToken cancellationToken) =>
        Run(cancellationToken, async () =>
        {
            var created = await sender.Send(new CreateRacquetMatchCommand(request), cancellationToken);
            return Results.Created($"/api/racquet-matches/{created.FixtureId}", created);
        });

    private static Task<IResult> UpdateRacquetMatch(
        Guid fixtureId,
        RacquetMatchRequest request,
        ISender sender,
        CancellationToken cancellationToken) =>
        Run(cancellationToken, async () => Results.Ok(await sender.Send(new UpdateRacquetMatchCommand(fixtureId, request), cancellationToken)));

    private static Task<IResult> DeleteRacquetMatch(
        Guid fixtureId,
        ISender sender,
        CancellationToken cancellationToken) =>
        Run(cancellationToken, async () =>
        {
            await sender.Send(new DeleteRacquetMatchCommand(fixtureId), cancellationToken);
            return Results.NoContent();
        });

    // Turns the expected errors into the right HTTP status code.
    private static async Task<IResult> Run(CancellationToken requestAborted, Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
        {
            return Results.StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
        catch (ValidationException ex)
        {
            var errors = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            return Results.ValidationProblem(errors);
        }
        catch (KeyNotFoundException ex)
        {
            return Results.Problem(ex.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (ConflictException ex)
        {
            return Results.Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
