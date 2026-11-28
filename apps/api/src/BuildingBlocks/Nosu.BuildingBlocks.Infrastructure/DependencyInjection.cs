using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Infrastructure.Authentication;
using Nosu.BuildingBlocks.Infrastructure.Persistence.Interceptors;
using Nosu.BuildingBlocks.Infrastructure.Tenancy;

namespace Nosu.BuildingBlocks.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureBuildingBlocks(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();

        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<HouseholdContext>();
        services.AddScoped<IHouseholdContext>(sp => sp.GetRequiredService<HouseholdContext>());
        services.AddScoped<IHouseholdContextSetter>(sp => sp.GetRequiredService<HouseholdContext>());

        services.TryAddScoped<IHouseholdMembershipVerifier, DenyAllHouseholdMembershipVerifier>();
        services.AddScoped<AuditableEntityInterceptor>();

        return services;
    }
}
