using System.Reflection;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Nosu.BuildingBlocks.Application.Behaviors;

namespace Nosu.BuildingBlocks.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationBuildingBlocks(
        this IServiceCollection services,
        params Assembly[] moduleAssemblies)
    {
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingPipelineBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationPipelineBehavior<,>));

        if (moduleAssemblies.Length > 0)
        {
            services.AddValidatorsFromAssemblies(moduleAssemblies, includeInternalTypes: true);
        }

        return services;
    }
}
