using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Abstractions;

public interface IHouseholdContext
{
    bool HasHousehold { get; }

    HouseholdId? HouseholdId { get; }

    HouseholdId RequiredHouseholdId { get; }
}
