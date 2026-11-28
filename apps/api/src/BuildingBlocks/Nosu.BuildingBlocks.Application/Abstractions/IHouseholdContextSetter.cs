using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Abstractions;

public interface IHouseholdContextSetter
{
    void SetHousehold(HouseholdId householdId);
}
