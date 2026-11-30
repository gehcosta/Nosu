using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Infrastructure.Persistence;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Infrastructure.Persistence;

internal sealed class IdentityDbContextDesignTimeFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    private const string _offlineDesignConnectionString =
        "Host=localhost;Port=5432;Database=nosu_design;Username=nosu;Password=nosu";

    public IdentityDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<IdentityDbContext>();
        optionsBuilder.UseNosuNpgsql(_offlineDesignConnectionString, IdentityDbContext.SchemaName);

        return new IdentityDbContext(optionsBuilder.Options, new DesignTimeHouseholdContext());
    }

    private sealed class DesignTimeHouseholdContext : IHouseholdContext
    {
        public bool HasHousehold => false;

        public HouseholdId? HouseholdId => null;

        public HouseholdId RequiredHouseholdId => throw new InvalidOperationException("No household in design-time context.");
    }
}
