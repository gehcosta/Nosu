namespace Nosu.Tools.Mcp.Tools.Queryn;

public enum SqlSafetyCategory
{
    Safe = 0,
    Delete = 1,
    Drop = 2,
    Administrative = 3,
    Invalid = 4,
}

public sealed record SqlClassificationResult(
    SqlSafetyCategory Category,
    bool RequiresConfirmation,
    IReadOnlyList<string> DetectedKeywords,
    string? ConfirmationQuestion = null,
    string? ValidationError = null);

public static class SqlSafetyClassifier
{
    private static readonly HashSet<string> _freelyAllowedVerbs = new(StringComparer.OrdinalIgnoreCase)
    {
        "SELECT",
        "VALUES",
        "TABLE",
        "UPDATE",
        "INSERT",
        "SHOW",
    };

    private static readonly HashSet<string> _adminFunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "PG_TERMINATE_BACKEND",
        "PG_CANCEL_BACKEND",
        "PG_RELOAD_CONF",
        "PG_ROTATE_LOGFILE",
        "PG_PROMOTE",
        "DBLINK_EXEC",
    };

    public static SqlClassificationResult Classify(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return new SqlClassificationResult(
                SqlSafetyCategory.Invalid,
                RequiresConfirmation: false,
                DetectedKeywords: [],
                ValidationError: "SQL command cannot be empty.");
        }

        var statements = TokenizeStatements(sql);
        if (statements.Count == 0)
        {
            return new SqlClassificationResult(
                SqlSafetyCategory.Invalid,
                RequiresConfirmation: false,
                DetectedKeywords: [],
                ValidationError: "SQL command contains no executable statements.");
        }

        var highestCategory = SqlSafetyCategory.Safe;
        var detectedKeywords = new List<string>();

        foreach (var statement in statements)
        {
            var (category, keywords) = ClassifyStatement(statement, 0);
            if (category == SqlSafetyCategory.Safe)
            {
                continue;
            }

            foreach (var keyword in keywords)
            {
                if (!detectedKeywords.Contains(keyword, StringComparer.OrdinalIgnoreCase))
                {
                    detectedKeywords.Add(keyword);
                }
            }

            if (GetSeverityRank(category) > GetSeverityRank(highestCategory))
            {
                highestCategory = category;
            }
        }

        if (highestCategory == SqlSafetyCategory.Safe)
        {
            return new SqlClassificationResult(
                SqlSafetyCategory.Safe,
                RequiresConfirmation: false,
                DetectedKeywords: []);
        }

        var question = BuildConfirmationQuestion(highestCategory, detectedKeywords);
        return new SqlClassificationResult(
            highestCategory,
            RequiresConfirmation: true,
            DetectedKeywords: detectedKeywords,
            ConfirmationQuestion: question);
    }

    private static int GetSeverityRank(SqlSafetyCategory category) =>
        category switch
        {
            SqlSafetyCategory.Safe => 0,
            SqlSafetyCategory.Administrative => 1,
            SqlSafetyCategory.Delete => 2,
            SqlSafetyCategory.Drop => 3,
            _ => 4,
        };

    private static string BuildConfirmationQuestion(
        SqlSafetyCategory category,
        IReadOnlyList<string> detectedKeywords)
    {
        var joinedKeywords = string.Join(", ", detectedKeywords);
        return category switch
        {
            SqlSafetyCategory.Drop =>
                $"Tem certeza que deseja executar este comando destrutivo ({joinedKeywords}) no banco de dados?",
            SqlSafetyCategory.Delete =>
                $"Tem certeza que deseja executar este comando de exclusão ({joinedKeywords}) no banco de dados?",
            _ =>
                $"Tem certeza que deseja executar este comando administrativo ({joinedKeywords}) no banco de dados?",
        };
    }

    private static (SqlSafetyCategory Category, IReadOnlyList<string> Keywords) ClassifyStatement(
        IReadOnlyList<SqlToken> tokens,
        int startIndex)
    {
        var firstWordIndex = FindNextWordIndex(tokens, startIndex);
        if (firstWordIndex < 0)
        {
            return (SqlSafetyCategory.Safe, []);
        }

        var leadingVerb = tokens[firstWordIndex].Text.ToUpperInvariant();

        if (leadingVerb == "EXPLAIN")
        {
            var innerIndex = SkipExplainPrefix(tokens, firstWordIndex + 1);
            if (innerIndex < 0)
            {
                return (SqlSafetyCategory.Safe, []);
            }

            return ClassifyStatement(tokens, innerIndex);
        }

        if (leadingVerb == "DROP")
        {
            return (SqlSafetyCategory.Drop, ["DROP"]);
        }

        if (leadingVerb == "DELETE")
        {
            return (SqlSafetyCategory.Delete, ["DELETE"]);
        }

        if (leadingVerb == "WITH")
        {
            return ClassifyWithStatement(tokens, firstWordIndex);
        }

        if (_freelyAllowedVerbs.Contains(leadingVerb))
        {
            return ScanEmbeddedRestrictedTokens(tokens, firstWordIndex);
        }

        var extraKeywords = new List<string> { leadingVerb };
        for (var i = firstWordIndex + 1; i < tokens.Count; i++)
        {
            if (tokens[i].Kind != SqlTokenKind.Word)
            {
                continue;
            }

            var upper = tokens[i].Text.ToUpperInvariant();
            if (upper is "DROP" or "DELETE" or "TRUNCATE" && !extraKeywords.Contains(upper, StringComparer.Ordinal))
            {
                extraKeywords.Add(upper);
            }
        }

        return (SqlSafetyCategory.Administrative, extraKeywords);
    }

    private static (SqlSafetyCategory Category, IReadOnlyList<string> Keywords) ClassifyWithStatement(
        IReadOnlyList<SqlToken> tokens,
        int withIndex)
    {
        var embeddedCheck = ScanEmbeddedRestrictedTokens(tokens, withIndex);
        if (embeddedCheck.Category != SqlSafetyCategory.Safe)
        {
            return embeddedCheck;
        }

        // Locate the main statement verb at parenthesis depth 0 after CTE definitions:
        // WITH [RECURSIVE] name [(cols)] AS [[NOT] MATERIALIZED] ( ... ) [, name AS ( ... )]* <MAIN_VERB>
        var baseDepth = tokens[withIndex].ParenDepth;
        var lastTopLevelCloseParen = -1;

        for (var i = withIndex + 1; i < tokens.Count; i++)
        {
            if (tokens[i].Kind == SqlTokenKind.CloseParen && tokens[i].ParenDepth == baseDepth)
            {
                lastTopLevelCloseParen = i;

                var nextIndex = FindNextNonTriviaIndex(tokens, i + 1);
                if (nextIndex >= 0 && tokens[nextIndex].Kind != SqlTokenKind.Comma)
                {
                    return ClassifyStatement(tokens, nextIndex);
                }
            }
        }

        if (lastTopLevelCloseParen < 0)
        {
            return (SqlSafetyCategory.Administrative, ["WITH"]);
        }

        return (SqlSafetyCategory.Safe, []);
    }

    private static (SqlSafetyCategory Category, IReadOnlyList<string> Keywords) ScanEmbeddedRestrictedTokens(
        IReadOnlyList<SqlToken> tokens,
        int startIndex)
    {
        for (var i = startIndex; i < tokens.Count; i++)
        {
            if (tokens[i].Kind != SqlTokenKind.Word)
            {
                continue;
            }

            var upper = tokens[i].Text.ToUpperInvariant();
            if (upper == "DROP")
            {
                return (SqlSafetyCategory.Drop, ["DROP"]);
            }

            if (upper == "DELETE")
            {
                return (SqlSafetyCategory.Delete, ["DELETE"]);
            }

            if (upper == "TRUNCATE")
            {
                return (SqlSafetyCategory.Administrative, ["TRUNCATE"]);
            }

            if (_adminFunctions.Contains(upper))
            {
                return (SqlSafetyCategory.Administrative, [upper]);
            }
        }

        return (SqlSafetyCategory.Safe, []);
    }

    private static int SkipExplainPrefix(IReadOnlyList<SqlToken> tokens, int index)
    {
        var current = index;
        if (current < tokens.Count && tokens[current].Kind == SqlTokenKind.OpenParen)
        {
            var targetDepth = tokens[current].ParenDepth - 1;
            current++;
            while (current < tokens.Count)
            {
                if (tokens[current].Kind == SqlTokenKind.CloseParen && tokens[current].ParenDepth == targetDepth)
                {
                    return FindNextWordIndex(tokens, current + 1);
                }

                current++;
            }

            return -1;
        }

        while (current < tokens.Count && tokens[current].Kind == SqlTokenKind.Word)
        {
            var upper = tokens[current].Text.ToUpperInvariant();
            if (upper is "ANALYZE" or "ANALYSE" or "VERBOSE")
            {
                current++;
                continue;
            }

            return current;
        }

        return FindNextWordIndex(tokens, current);
    }

    private static int FindNextWordIndex(IReadOnlyList<SqlToken> tokens, int startIndex)
    {
        for (var i = startIndex; i < tokens.Count; i++)
        {
            if (tokens[i].Kind == SqlTokenKind.Word)
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindNextNonTriviaIndex(IReadOnlyList<SqlToken> tokens, int startIndex) =>
        startIndex < tokens.Count ? startIndex : -1;

    private static List<List<SqlToken>> TokenizeStatements(string sql)
    {
        var statements = new List<List<SqlToken>>();
        var currentStatement = new List<SqlToken>();
        var parenDepth = 0;
        var length = sql.Length;
        var i = 0;

        while (i < length)
        {
            var ch = sql[i];

            if (char.IsWhiteSpace(ch))
            {
                i++;
                continue;
            }

            // Single-line comment: -- ...
            if (ch == '-' && i + 1 < length && sql[i + 1] == '-')
            {
                i += 2;
                while (i < length && sql[i] != '\n')
                {
                    i++;
                }

                continue;
            }

            // Nested block comment: /* ... */
            if (ch == '/' && i + 1 < length && sql[i + 1] == '*')
            {
                i += 2;
                var commentDepth = 1;
                while (i < length && commentDepth > 0)
                {
                    if (sql[i] == '/' && i + 1 < length && sql[i + 1] == '*')
                    {
                        commentDepth++;
                        i += 2;
                    }
                    else if (sql[i] == '*' && i + 1 < length && sql[i + 1] == '/')
                    {
                        commentDepth--;
                        i += 2;
                    }
                    else
                    {
                        i++;
                    }
                }

                continue;
            }

            // Escape string literal E'...' or standard single-quoted string literal '...'
            if (ch == '\'' || ((ch is 'e' or 'E') && i + 1 < length && sql[i + 1] == '\''))
            {
                var isEscapeString = ch is 'e' or 'E';
                i += isEscapeString ? 2 : 1;

                while (i < length)
                {
                    if (isEscapeString && sql[i] == '\\' && i + 1 < length)
                    {
                        i += 2;
                        continue;
                    }

                    if (sql[i] == '\'')
                    {
                        if (i + 1 < length && sql[i + 1] == '\'')
                        {
                            i += 2;
                            continue;
                        }

                        i++;
                        break;
                    }

                    i++;
                }

                currentStatement.Add(new SqlToken(SqlTokenKind.StringLiteral, string.Empty, parenDepth));
                continue;
            }

            // Double-quoted identifier "..."
            if (ch == '"')
            {
                i++;
                while (i < length)
                {
                    if (sql[i] == '"')
                    {
                        if (i + 1 < length && sql[i + 1] == '"')
                        {
                            i += 2;
                            continue;
                        }

                        i++;
                        break;
                    }

                    i++;
                }

                currentStatement.Add(new SqlToken(SqlTokenKind.QuotedIdentifier, string.Empty, parenDepth));
                continue;
            }

            // PostgreSQL dollar-quoted string literal: $$...$$ or $tag$...$tag$
            if (ch == '$' && TryReadDollarTag(sql, i, out var dollarTag))
            {
                i += dollarTag.Length;
                var closingIndex = sql.IndexOf(dollarTag, i, StringComparison.Ordinal);
                i = closingIndex >= 0 ? closingIndex + dollarTag.Length : length;
                currentStatement.Add(new SqlToken(SqlTokenKind.StringLiteral, string.Empty, parenDepth));
                continue;
            }

            if (ch == '(')
            {
                parenDepth++;
                currentStatement.Add(new SqlToken(SqlTokenKind.OpenParen, "(", parenDepth));
                i++;
                continue;
            }

            if (ch == ')')
            {
                parenDepth = Math.Max(0, parenDepth - 1);
                currentStatement.Add(new SqlToken(SqlTokenKind.CloseParen, ")", parenDepth));
                i++;
                continue;
            }

            if (ch == ',')
            {
                currentStatement.Add(new SqlToken(SqlTokenKind.Comma, ",", parenDepth));
                i++;
                continue;
            }

            if (ch == ';' && parenDepth == 0)
            {
                if (currentStatement.Count > 0)
                {
                    statements.Add(currentStatement);
                    currentStatement = [];
                }

                i++;
                continue;
            }

            if (IsIdentifierStart(ch))
            {
                var start = i;
                i++;
                while (i < length && IsIdentifierPart(sql[i]))
                {
                    i++;
                }

                var word = sql[start..i];
                currentStatement.Add(new SqlToken(SqlTokenKind.Word, word, parenDepth));
                continue;
            }

            currentStatement.Add(new SqlToken(SqlTokenKind.Symbol, ch.ToString(), parenDepth));
            i++;
        }

        if (currentStatement.Count > 0)
        {
            statements.Add(currentStatement);
        }

        return statements;
    }

    private static bool TryReadDollarTag(string sql, int startIndex, out string tag)
    {
        tag = string.Empty;
        if (startIndex + 1 >= sql.Length || sql[startIndex] != '$')
        {
            return false;
        }

        if (sql[startIndex + 1] == '$')
        {
            tag = "$$";
            return true;
        }

        if (!char.IsLetter(sql[startIndex + 1]) && sql[startIndex + 1] != '_')
        {
            return false;
        }

        var cursor = startIndex + 2;
        while (cursor < sql.Length && (char.IsLetterOrDigit(sql[cursor]) || sql[cursor] == '_'))
        {
            cursor++;
        }

        if (cursor < sql.Length && sql[cursor] == '$')
        {
            tag = sql[startIndex..(cursor + 1)];
            return true;
        }

        return false;
    }

    private static bool IsIdentifierStart(char ch) => char.IsLetter(ch) || ch == '_';

    private static bool IsIdentifierPart(char ch) => char.IsLetterOrDigit(ch) || ch is '_' or '$';

    private enum SqlTokenKind
    {
        Word,
        StringLiteral,
        QuotedIdentifier,
        OpenParen,
        CloseParen,
        Comma,
        Symbol,
    }

    private readonly record struct SqlToken(SqlTokenKind Kind, string Text, int ParenDepth);
}
