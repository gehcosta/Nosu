using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Infrastructure.Tenancy;

internal sealed class DenyAllHouseholdMembershipVerifier : IHouseholdMembershipVerifier
{
    public Task<bool> IsActiveMemberAsync(
        UserId userId,
        HouseholdId householdId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
