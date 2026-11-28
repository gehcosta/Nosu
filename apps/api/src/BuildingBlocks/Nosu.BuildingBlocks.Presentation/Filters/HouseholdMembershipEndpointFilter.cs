using Microsoft.AspNetCore.Http;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Presentation.Results;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Presentation.Filters;

public sealed class HouseholdMembershipEndpointFilter(
    ICurrentUser currentUser,
    IHouseholdMembershipVerifier membershipVerifier,
    IHouseholdContextSetter householdContextSetter)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return ApiResults.Problem(
                Error.Unauthorized("Auth.Unauthorized", "Authentication is required."));
        }

        if (!context.HttpContext.Request.RouteValues.TryGetValue("householdId", out var rawHouseholdId) ||
            rawHouseholdId is null ||
            !Guid.TryParse(rawHouseholdId.ToString(), out var parsedGuid) ||
            parsedGuid == Guid.Empty)
        {
            return ApiResults.Problem(
                Error.NotFound("Households.NotFound", "The requested household was not found."));
        }

        var householdId = new HouseholdId(parsedGuid);
        var isMember = await membershipVerifier.IsActiveMemberAsync(
            userId,
            householdId,
            context.HttpContext.RequestAborted);

        if (!isMember)
        {
            return ApiResults.Problem(
                Error.NotFound("Households.NotFound", "The requested household was not found."));
        }

        householdContextSetter.SetHousehold(householdId);
        return await next(context);
    }
}
