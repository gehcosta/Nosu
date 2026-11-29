using Microsoft.Extensions.Options;
using Nosu.Tools.Mcp.Configuration;
using Nosu.Tools.Mcp.Tools.Queryn;
using Shouldly;
using Xunit;

namespace Nosu.Tools.Mcp.Tests;

public sealed class ConfirmationStoreTests
{
    [Fact]
    public void TryConsume_WhenValidTokenAndExactSql_AllowsSingleUseOnly()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 28, 22, 0, 0, TimeSpan.Zero));
        var store = CreateStore(clock, ttlMinutes: 5);
        const string sql = "DELETE FROM sample_items WHERE id = '1'";

        var ticket = store.Issue(sql, SqlSafetyCategory.Delete);

        store.TryConsume(ticket.Token, sql).ShouldBeTrue();
        store.TryConsume(ticket.Token, sql).ShouldBeFalse();
    }

    [Fact]
    public void TryConsume_WhenSqlChangesAfterIssue_ReturnsFalse()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 28, 22, 0, 0, TimeSpan.Zero));
        var store = CreateStore(clock, ttlMinutes: 5);

        var ticket = store.Issue("DELETE FROM sample_items WHERE id = '1'", SqlSafetyCategory.Delete);

        store.TryConsume(ticket.Token, "DROP TABLE sample_items").ShouldBeFalse();
    }

    [Fact]
    public void TryConsume_WhenTokenExpires_ReturnsFalse()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 28, 22, 0, 0, TimeSpan.Zero));
        var store = CreateStore(clock, ttlMinutes: 5);
        const string sql = "DROP TABLE sample_items";

        var ticket = store.Issue(sql, SqlSafetyCategory.Drop);
        clock.Advance(TimeSpan.FromMinutes(6));

        store.TryConsume(ticket.Token, sql).ShouldBeFalse();
    }

    private static ConfirmationStore CreateStore(TimeProvider clock, int ttlMinutes) =>
        new(
            clock,
            Options.Create(new QuerynOptions
            {
                ConfirmationTtlMinutes = ttlMinutes,
            }));

    private sealed class ManualTimeProvider(DateTimeOffset initialUtc) : TimeProvider
    {
        private DateTimeOffset _utcNow = initialUtc;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }
}
