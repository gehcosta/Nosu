using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nosu.BuildingBlocks.Presentation.Filters;

namespace Nosu.BuildingBlocks.Presentation.Endpoints;

public static class EndpointExtensions
{
    public static IServiceCollection AddEndpoints(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        var descriptors = assemblies
            .SelectMany(a => a.DefinedTypes)
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                && t.IsAssignableTo(typeof(IEndpoint)))
            .Select(t => ServiceDescriptor.Transient(typeof(IEndpoint), t))
            .ToArray();

        services.TryAddEnumerable(descriptors);
        return services;
    }

    public static IApplicationBuilder MapEndpoints(
        this WebApplication app,
        RouteGroupBuilder? routeGroupBuilder = null)
    {
        var endpoints = app.Services.GetRequiredService<IEnumerable<IEndpoint>>();
        IEndpointRouteBuilder builder = routeGroupBuilder is null ? app : routeGroupBuilder;

        foreach (var endpoint in endpoints)
        {
            endpoint.MapEndpoint(builder);
        }

        return app;
    }

    public static RouteGroupBuilder MapHouseholdGroup(
        this IEndpointRouteBuilder app,
        string resourcePrefix)
    {
        var trimmed = resourcePrefix.Trim('/');
        var pattern = string.IsNullOrEmpty(trimmed)
            ? "/api/v1/households/{householdId:guid}"
            : $"/api/v1/households/{{householdId:guid}}/{trimmed}";

        return app
            .MapGroup(pattern)
            .RequireAuthorization()
            .AddEndpointFilter<HouseholdMembershipEndpointFilter>();
    }
}
