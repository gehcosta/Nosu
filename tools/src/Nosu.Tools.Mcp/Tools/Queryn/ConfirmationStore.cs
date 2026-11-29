using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Nosu.Tools.Mcp.Configuration;

namespace Nosu.Tools.Mcp.Tools.Queryn;

public sealed record ConfirmationTicket(string Token, DateTimeOffset ExpiresAtUtc);

public interface IConfirmationStore
{
    ConfirmationTicket Issue(string sql, SqlSafetyCategory category);

    bool TryConsume(string token, string sql);
}

public sealed class ConfirmationStore(
    TimeProvider timeProvider,
    IOptions<QuerynOptions> options)
    : IConfirmationStore
{
    private readonly ConcurrentDictionary<string, PendingConfirmation> _entries = new(StringComparer.OrdinalIgnoreCase);

    public ConfirmationTicket Issue(string sql, SqlSafetyCategory category)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        PurgeExpiredEntries();

        var ttlMinutes = Math.Max(1, options.Value.ConfirmationTtlMinutes);
        var expiresAt = timeProvider.GetUtcNow().AddMinutes(ttlMinutes);
        var token = RandomNumberGenerator.GetHexString(16);
        var sqlHash = ComputeNormalizedSqlHash(sql);

        _entries[token] = new PendingConfirmation(sqlHash, category, expiresAt);

        return new ConfirmationTicket(token, expiresAt);
    }

    public bool TryConsume(string token, string sql)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(sql))
        {
            return false;
        }

        if (!_entries.TryRemove(token.Trim(), out var pending))
        {
            return false;
        }

        if (timeProvider.GetUtcNow() > pending.ExpiresAtUtc)
        {
            return false;
        }

        var candidateHash = ComputeNormalizedSqlHash(sql);
        return CryptographicOperations.FixedTimeEquals(pending.SqlHash, candidateHash);
    }

    private void PurgeExpiredEntries()
    {
        var now = timeProvider.GetUtcNow();
        foreach (var pair in _entries)
        {
            if (now > pair.Value.ExpiresAtUtc)
            {
                _entries.TryRemove(pair.Key, out _);
            }
        }
    }

    private static byte[] ComputeNormalizedSqlHash(string sql) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(sql.Trim()));

    private sealed record PendingConfirmation(
        byte[] SqlHash,
        SqlSafetyCategory Category,
        DateTimeOffset ExpiresAtUtc);
}
