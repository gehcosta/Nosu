using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Nosu.BuildingBlocks.Infrastructure.Persistence;

public static class PostgresDbContextOptionsExtensions
{
    public static DbContextOptionsBuilder UseNosuNpgsql(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString,
        string schema,
        Action<NpgsqlDbContextOptionsBuilder>? configureNpgsql = null)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);

        var normalizedConnectionString = PostgresConnectionStringResolver.Resolve(connectionString);

        return optionsBuilder
            .UseNpgsql(
                normalizedConnectionString,
                npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__ef_migrations_history", schema);
                    configureNpgsql?.Invoke(npgsql);
                })
            .UseSnakeCaseNamingConvention();
    }
}
