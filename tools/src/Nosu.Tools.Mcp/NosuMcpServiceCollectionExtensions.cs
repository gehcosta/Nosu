using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nosu.Tools.Mcp.Abstractions;

namespace Nosu.Tools.Mcp;

public static class NosuMcpServiceCollectionExtensions
{
    public static IServiceCollection AddNosuMcpToolModules(
        this IServiceCollection services,
        IConfiguration configuration,
        Assembly? assembly = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var targetAssembly = assembly ?? typeof(NosuMcpServiceCollectionExtensions).Assembly;

        var moduleTypes = targetAssembly
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false } && typeof(IMcpToolModule).IsAssignableFrom(t));

        foreach (var moduleType in moduleTypes)
        {
            if (Activator.CreateInstance(moduleType) is IMcpToolModule module)
            {
                module.RegisterServices(services, configuration);
            }
        }

        return services;
    }
}
