using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Infrastructure.Authentication;
using Nosu.BuildingBlocks.Infrastructure.Persistence;
using Nosu.BuildingBlocks.Infrastructure.Persistence.Interceptors;
using Nosu.BuildingBlocks.Infrastructure.Tenancy;
using Npgsql;

namespace Nosu.BuildingBlocks.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureBuildingBlocks(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();

        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<HouseholdContext>();
        services.AddScoped<IHouseholdContext>(sp => sp.GetRequiredService<HouseholdContext>());
        services.AddScoped<IHouseholdContextSetter>(sp => sp.GetRequiredService<HouseholdContext>());

        services.TryAddScoped<IHouseholdMembershipVerifier, DenyAllHouseholdMembershipVerifier>();
        services.TryAddScoped<IPermissionProvider, DenyAllPermissionProvider>();
        services.AddScoped<AuditableEntityInterceptor>();

        if (configuration is not null &&
            PostgresConnectionStringResolver.TryResolve(configuration, out var resolvedConnectionString) &&
            !string.IsNullOrWhiteSpace(resolvedConnectionString))
        {
            services.TryAddSingleton(_ => new NpgsqlDataSourceBuilder(resolvedConnectionString).Build());
        }

        services
            .AddHealthChecks()
            .AddCheck<PostgresConnectivityHealthCheck>("postgres", tags: ["ready"]);

        return services;
    }
}
