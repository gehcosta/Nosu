using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Nosu.Tools.Mcp.Abstractions;

/// <summary>
/// Extensibility contract for registering tool domains (e.g., Queryn, future Logs, KnowledgeBase)
/// into the Nōsu MCP server host.
/// </summary>
public interface IMcpToolModule
{
    void RegisterServices(IServiceCollection services, IConfiguration configuration);
}
