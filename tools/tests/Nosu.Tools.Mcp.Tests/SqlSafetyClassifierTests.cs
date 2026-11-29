using Nosu.Tools.Mcp.Tools.Queryn;
using Shouldly;
using Xunit;

namespace Nosu.Tools.Mcp.Tests;

public sealed class SqlSafetyClassifierTests
{
    [Theory]
    [InlineData("SELECT * FROM information_schema.tables WHERE table_schema = 'public'")]
    [InlineData("UPDATE chores SET title = 'Drop trash and delete dust' WHERE id = '01950000-0000-7000-8000-000000000001'")]
    [InlineData("INSERT INTO items (id, label) VALUES ('1', 'DROP TABLE x') ON CONFLICT (id) DO UPDATE SET label = EXCLUDED.label")]
    [InlineData("WITH summary AS (SELECT 1 AS total) SELECT total FROM summary")]
    [InlineData("EXPLAIN SELECT 1")]
    [InlineData("EXPLAIN (ANALYZE, BUFFERS) SELECT 1")]
    [InlineData("SHOW server_version")]
    [InlineData("SELECT \"delete\", \"drop\" FROM sample_table")]
    public void Classify_WhenSafeSelectUpdateInsertOrExplain_ReturnsSafeWithoutConfirmation(string sql)
    {
        var result = SqlSafetyClassifier.Classify(sql);

        result.Category.ShouldBe(SqlSafetyCategory.Safe);
        result.RequiresConfirmation.ShouldBeFalse();
        result.DetectedKeywords.ShouldBeEmpty();
        result.ConfirmationQuestion.ShouldBeNull();
    }

    [Theory]
    [InlineData("DELETE FROM chores WHERE id = '1'")]
    [InlineData("-- cleanup\n/* comment */ DELETE FROM users")]
    [InlineData("WITH deleted_rows AS (DELETE FROM logs RETURNING id) SELECT * FROM deleted_rows")]
    [InlineData("EXPLAIN ANALYZE DELETE FROM logs")]
    [InlineData("SELECT 1; DELETE FROM logs WHERE created_at < now()")]
    public void Classify_WhenDeleteCommandOrDeleteCte_RequiresDeleteConfirmation(string sql)
    {
        var result = SqlSafetyClassifier.Classify(sql);

        result.Category.ShouldBe(SqlSafetyCategory.Delete);
        result.RequiresConfirmation.ShouldBeTrue();
        result.DetectedKeywords.ShouldContain("DELETE");
        result.ConfirmationQuestion.ShouldNotBeNullOrWhiteSpace();
        result.ConfirmationQuestion.ShouldContain("Tem certeza");
    }

    [Theory]
    [InlineData("DROP TABLE IF EXISTS sample_table")]
    [InlineData("DROP SCHEMA test_e2e CASCADE")]
    [InlineData("SELECT 1; DROP INDEX ix_sample")]
    public void Classify_WhenDropCommand_RequiresDropConfirmation(string sql)
    {
        var result = SqlSafetyClassifier.Classify(sql);

        result.Category.ShouldBe(SqlSafetyCategory.Drop);
        result.RequiresConfirmation.ShouldBeTrue();
        result.DetectedKeywords.ShouldContain("DROP");
        result.ConfirmationQuestion.ShouldNotBeNullOrWhiteSpace();
        result.ConfirmationQuestion.ShouldContain("Tem certeza");
    }

    [Theory]
    [InlineData("TRUNCATE TABLE logs", "TRUNCATE")]
    [InlineData("ALTER TABLE users ADD COLUMN nickname text", "ALTER")]
    [InlineData("CREATE TABLE temp_probe (id uuid primary key)", "CREATE")]
    [InlineData("GRANT SELECT ON ALL TABLES IN SCHEMA public TO neondb_owner", "GRANT")]
    [InlineData("REVOKE ALL ON SCHEMA public FROM PUBLIC", "REVOKE")]
    [InlineData("VACUUM ANALYZE", "VACUUM")]
    [InlineData("DO $$ BEGIN PERFORM 1; END $$;", "DO")]
    [InlineData("SET ROLE postgres", "SET")]
    [InlineData("DISCARD ALL", "DISCARD")]
    [InlineData("SELECT pg_terminate_backend(99999)", "PG_TERMINATE_BACKEND")]
    public void Classify_WhenAdministrativeOrDdlCommand_RequiresAdministrativeConfirmation(
        string sql,
        string expectedKeyword)
    {
        var result = SqlSafetyClassifier.Classify(sql);

        result.Category.ShouldBe(SqlSafetyCategory.Administrative);
        result.RequiresConfirmation.ShouldBeTrue();
        result.DetectedKeywords.ShouldContain(expectedKeyword);
        result.ConfirmationQuestion.ShouldNotBeNullOrWhiteSpace();
        result.ConfirmationQuestion.ShouldContain("Tem certeza");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-- only a comment\n/* block comment */")]
    public void Classify_WhenEmptyOrCommentOnly_ReturnsInvalid(string sql)
    {
        var result = SqlSafetyClassifier.Classify(sql);

        result.Category.ShouldBe(SqlSafetyCategory.Invalid);
        result.RequiresConfirmation.ShouldBeFalse();
        result.ValidationError.ShouldNotBeNullOrWhiteSpace();
    }
}
