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
        return optionsBuilder
            .UseNpgsql(
                connectionString,
                npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__ef_migrations_history", schema);
                    configureNpgsql?.Invoke(npgsql);
                })
            .UseSnakeCaseNamingConvention();
    }
}
