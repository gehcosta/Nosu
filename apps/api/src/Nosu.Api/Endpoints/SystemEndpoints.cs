using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Nosu.Api.SystemStatus;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Nosu.BuildingBlocks.Presentation.Results;

namespace Nosu.Api.Endpoints;

internal sealed class SystemEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1").WithTags("System");

        group
            .MapGet("/status", GetStatusAsync)
            .AllowAnonymous()
            .WithName("GetSystemStatus")
            .WithSummary("Retorna o status operacional da API Nōsu.");
    }

    private static async Task<Results<Ok<SystemStatusResponse>, ProblemHttpResult>> GetStatusAsync(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSystemStatusQuery(), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(result.Value)
            : ApiResults.Problem(result);
    }
}
