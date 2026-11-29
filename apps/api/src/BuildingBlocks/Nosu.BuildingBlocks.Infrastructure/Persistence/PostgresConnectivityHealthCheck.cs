using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Nosu.BuildingBlocks.Infrastructure.Persistence;

public sealed partial class PostgresConnectivityHealthCheck(
    IServiceProvider serviceProvider,
    ILogger<PostgresConnectivityHealthCheck> logger)
    : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var dataSource = serviceProvider.GetService<NpgsqlDataSource>();
        if (dataSource is null)
        {
            return HealthCheckResult.Degraded("PostgreSQL data source is not configured.");
        }

        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1;");
            await command.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy("PostgreSQL connection is healthy.");
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or TimeoutException)
        {
            LogHealthCheckFailed(logger, ex.GetType().Name);
            return HealthCheckResult.Unhealthy("PostgreSQL connection check failed.");
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "PostgreSQL readiness check failed with exception type {ExceptionType}.")]
    private static partial void LogHealthCheckFailed(ILogger logger, string exceptionType);
}
