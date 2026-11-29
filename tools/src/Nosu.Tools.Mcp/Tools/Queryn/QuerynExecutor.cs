using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nosu.Tools.Mcp.Configuration;
using Npgsql;

namespace Nosu.Tools.Mcp.Tools.Queryn;

public interface IPostgresDataSourceAccessor : IAsyncDisposable
{
    NpgsqlDataSource GetDataSource();
}

public sealed class LazyPostgresDataSourceAccessor(IConfiguration configuration) : IPostgresDataSourceAccessor
{
    private readonly Lock _sync = new();
    private NpgsqlDataSource? _dataSource;

    public NpgsqlDataSource GetDataSource()
    {
        if (_dataSource is not null)
        {
            return _dataSource;
        }

        lock (_sync)
        {
            if (_dataSource is null)
            {
                var connectionString = PostgresConnectionResolver.ResolveFromConfiguration(configuration);
                _dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
            }

            return _dataSource;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_dataSource is not null)
        {
            await _dataSource.DisposeAsync();
        }
    }
}

public sealed record QueryExecutionOutput(
    long DurationMs,
    int RecordsAffected,
    IReadOnlyList<QuerynResultSet> ResultSets);

public interface IQuerynExecutor
{
    Task<QueryExecutionOutput> ExecuteAsync(
        string sql,
        int? requestedMaxRows,
        CancellationToken cancellationToken = default);
}

public sealed partial class QuerynExecutor(
    IPostgresDataSourceAccessor dataSourceAccessor,
    IOptions<QuerynOptions> options,
    ILogger<QuerynExecutor> logger)
    : IQuerynExecutor
{
    public async Task<QueryExecutionOutput> ExecuteAsync(
        string sql,
        int? requestedMaxRows,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        var config = options.Value;
        var maxRows = ResolveMaxRows(requestedMaxRows, config.DefaultMaxRows, config.MaxAllowedRows);
        var timeoutSeconds = Math.Clamp(config.CommandTimeoutSeconds, 1, 300);

        var dataSource = dataSourceAccessor.GetDataSource();
        var stopwatch = Stopwatch.StartNew();

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection)
        {
            CommandTimeout = timeoutSeconds,
        };

        var resultSets = new List<QuerynResultSet>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        do
        {
            if (reader.FieldCount <= 0)
            {
                continue;
            }

            var columns = new string[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
            {
                var name = reader.GetName(i);
                columns[i] = string.IsNullOrWhiteSpace(name) ? $"column_{i + 1}" : name;
            }

            var rows = new List<IReadOnlyDictionary<string, object?>>();
            var hasMoreRows = false;

            while (await reader.ReadAsync(cancellationToken))
            {
                if (rows.Count >= maxRows)
                {
                    hasMoreRows = true;
                    break;
                }

                var row = new Dictionary<string, object?>(reader.FieldCount, StringComparer.Ordinal);
                for (var colIndex = 0; colIndex < reader.FieldCount; colIndex++)
                {
                    var columnName = EnsureUniqueColumnName(row, columns[colIndex], colIndex);
                    var rawValue = reader.IsDBNull(colIndex) ? null : reader.GetValue(colIndex);
                    row[columnName] = NormalizeValueForJson(rawValue);
                }

                rows.Add(row);
            }

            resultSets.Add(new QuerynResultSet(columns, rows, rows.Count, hasMoreRows));
        }
        while (await reader.NextResultAsync(cancellationToken));

        var recordsAffected = reader.RecordsAffected;
        stopwatch.Stop();

        LogQueryExecuted(logger, resultSets.Count, recordsAffected, stopwatch.ElapsedMilliseconds);

        return new QueryExecutionOutput(
            stopwatch.ElapsedMilliseconds,
            recordsAffected,
            resultSets);
    }

    private static int ResolveMaxRows(int? requested, int defaultMax, int maxAllowed)
    {
        var safeDefault = Math.Max(1, defaultMax);
        var safeCap = Math.Max(safeDefault, maxAllowed);

        if (requested is null or <= 0)
        {
            return safeDefault;
        }

        return Math.Min(requested.Value, safeCap);
    }

    private static string EnsureUniqueColumnName(
        Dictionary<string, object?> row,
        string candidate,
        int index) =>
        row.ContainsKey(candidate) ? $"{candidate}_{index + 1}" : candidate;

    private static object? NormalizeValueForJson(object? value) =>
        value switch
        {
            null or DBNull => null,
            bool or byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal => value,
            string text => text,
            Guid guid => guid.ToString(),
            DateTimeOffset dto => dto.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            DateTime dt => (dt.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                : dt.ToUniversalTime()).ToString("O", CultureInfo.InvariantCulture),
            DateOnly dateOnly => dateOnly.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeOnly timeOnly => timeOnly.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture),
            TimeSpan timeSpan => timeSpan.ToString("c", CultureInfo.InvariantCulture),
            byte[] bytes => $"0x{Convert.ToHexStringLower(bytes)}",
            JsonDocument jsonDoc => jsonDoc.RootElement.Clone(),
            JsonElement jsonElement => jsonElement.Clone(),
            Array array => NormalizeArray(array),
            _ => value.ToString(),
        };

    private static object?[] NormalizeArray(Array array)
    {
        var items = new object?[array.Length];
        for (var i = 0; i < array.Length; i++)
        {
            items[i] = NormalizeValueForJson(array.GetValue(i));
        }

        return items;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Queryn executed SQL command with {ResultSetCount} result set(s), {RecordsAffected} affected record(s) in {DurationMs} ms.")]
    private static partial void LogQueryExecuted(
        ILogger logger,
        int resultSetCount,
        int recordsAffected,
        long durationMs);
}
