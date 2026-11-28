using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Infrastructure.Tenancy;

internal sealed class HouseholdContext : IHouseholdContext, IHouseholdContextSetter
{
    public bool HasHousehold => HouseholdId.HasValue;

    public HouseholdId? HouseholdId { get; private set; }

    public HouseholdId RequiredHouseholdId =>
        HouseholdId ?? throw new InvalidOperationException(
            "No active household has been established for the current request.");

    public void SetHousehold(HouseholdId householdId)
    {
        if (householdId == Nosu.SharedKernel.HouseholdId.Empty)
        {
            throw new ArgumentException("HouseholdId cannot be empty.", nameof(householdId));
        }

        HouseholdId = householdId;
    }
}
