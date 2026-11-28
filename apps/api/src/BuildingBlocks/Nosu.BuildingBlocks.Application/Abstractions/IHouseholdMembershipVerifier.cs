using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Abstractions;

public interface IHouseholdMembershipVerifier
{
    Task<bool> IsActiveMemberAsync(
        UserId userId,
        HouseholdId householdId,
        CancellationToken cancellationToken = default);
}
