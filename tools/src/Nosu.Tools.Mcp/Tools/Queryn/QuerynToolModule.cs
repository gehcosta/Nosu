using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nosu.Tools.Mcp.Abstractions;
using Nosu.Tools.Mcp.Configuration;

namespace Nosu.Tools.Mcp.Tools.Queryn;

public sealed class QuerynToolModule : IMcpToolModule
{
    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(configuration);
        services.Configure<QuerynOptions>(configuration.GetSection(QuerynOptions.SectionName));
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IConfirmationStore, ConfirmationStore>();
        services.TryAddSingleton<IPostgresDataSourceAccessor, LazyPostgresDataSourceAccessor>();
        services.TryAddSingleton<IQuerynExecutor, QuerynExecutor>();
    }
}
