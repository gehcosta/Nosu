using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Npgsql;

namespace Nosu.Tools.Mcp.Tools.Queryn;

[McpServerToolType]
public sealed partial class QuerynTool(
    IConfirmationStore confirmationStore,
    IQuerynExecutor executor,
    ILogger<QuerynTool> logger)
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    [McpServerTool(
        Name = "Queryn",
        Title = "Queryn",
        Destructive = false,
        ReadOnly = false)]
    [Description(
        "Executes PostgreSQL queries and verification commands for Nōsu E2E workflows. " +
        "SELECT, UPDATE, INSERT, SHOW, and safe CTE/EXPLAIN queries execute directly. " +
        "DELETE, DROP, and administrative/DDL commands require explicit user confirmation before execution.")]
    public async Task<string> QuerynAsync(
        [Description("SQL query or command to execute against the Nōsu PostgreSQL database.")]
        string sql,
        [Description("Optional single-use confirmation token returned by a previous Queryn call when confirming a DELETE, DROP, or administrative command.")]
        string? confirmationToken = null,
        [Description("Optional maximum number of rows per result set (default 100, max 1000).")]
        int? maxRows = null,
        McpServer? mcpServer = null,
        CancellationToken cancellationToken = default)
    {
        var classification = SqlSafetyClassifier.Classify(sql);

        if (classification.Category == SqlSafetyCategory.Invalid)
        {
            return Serialize(new QuerynResponse
            {
                Status = "invalid_sql",
                Classification = "INVALID",
                RequiresConfirmation = false,
                Message = classification.ValidationError ?? "Invalid SQL statement.",
            });
        }

        var categoryName = FormatCategory(classification.Category);

        if (classification.RequiresConfirmation)
        {
            var authorized = await AuthorizeRestrictedCommandAsync(
                sql,
                classification,
                confirmationToken,
                mcpServer,
                cancellationToken);

            if (authorized.EarlyResponse is not null)
            {
                return Serialize(authorized.EarlyResponse);
            }
        }

        try
        {
            var output = await executor.ExecuteAsync(sql, maxRows, cancellationToken);

            return Serialize(new QuerynResponse
            {
                Status = "executed",
                Classification = categoryName,
                RequiresConfirmation = classification.RequiresConfirmation,
                DetectedKeywords = classification.DetectedKeywords.Count > 0
                    ? classification.DetectedKeywords
                    : null,
                ExecutionDurationMs = output.DurationMs,
                RecordsAffected = output.RecordsAffected >= 0 ? output.RecordsAffected : null,
                ResultSets = output.ResultSets,
            });
        }
        catch (PostgresException pgEx)
        {
            LogPostgresExecutionError(logger, pgEx.SqlState);

            return Serialize(new QuerynResponse
            {
                Status = "error",
                Classification = categoryName,
                RequiresConfirmation = classification.RequiresConfirmation,
                SqlState = pgEx.SqlState,
                Message = pgEx.MessageText,
            });
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or TimeoutException)
        {
            LogGeneralExecutionError(logger, ex.GetType().Name);

            return Serialize(new QuerynResponse
            {
                Status = "error",
                Classification = categoryName,
                RequiresConfirmation = classification.RequiresConfirmation,
                Message = ex is InvalidOperationException
                    ? ex.Message
                    : $"Database command execution failed ({ex.GetType().Name}).",
            });
        }
    }

    private async Task<(bool Approved, QuerynResponse? EarlyResponse)> AuthorizeRestrictedCommandAsync(
        string sql,
        SqlClassificationResult classification,
        string? confirmationToken,
        McpServer? mcpServer,
        CancellationToken cancellationToken)
    {
        var categoryName = FormatCategory(classification.Category);
        var question = classification.ConfirmationQuestion
            ?? "Tem certeza que deseja executar este comando no banco de dados?";

        if (!string.IsNullOrWhiteSpace(confirmationToken))
        {
            if (confirmationStore.TryConsume(confirmationToken, sql))
            {
                LogConfirmationApprovedViaToken(logger, categoryName);
                return (true, null);
            }

            var reissued = confirmationStore.Issue(sql, classification.Category);
            return (false, new QuerynResponse
            {
                Status = "confirmation_required",
                Classification = categoryName,
                RequiresConfirmation = true,
                DetectedKeywords = classification.DetectedKeywords,
                ConfirmationQuestion = question,
                ConfirmationToken = reissued.Token,
                ConfirmationExpiresAtUtc = reissued.ExpiresAtUtc,
                Message = "O token de confirmação informado é inválido, expirou ou não corresponde ao comando SQL atual.",
                Instructions = BuildConfirmationInstructions(question, reissued.Token),
            });
        }

        if (mcpServer?.ClientCapabilities?.Elicitation is not null)
        {
            try
            {
                var elicitParams = new ElicitRequestParams
                {
                    Message = $"{question}\n\nSQL:\n{sql.Trim()}",
                    RequestedSchema = new ElicitRequestParams.RequestSchema
                    {
                        Properties = new Dictionary<string, ElicitRequestParams.PrimitiveSchemaDefinition>(StringComparer.Ordinal)
                        {
                            ["confirm"] = new ElicitRequestParams.BooleanSchema
                            {
                                Title = "Confirmar execução",
                                Description = "Confirmo que tenho certeza e autorizo a execução deste comando.",
                                Default = false,
                            },
                        },
                        Required = ["confirm"],
                    },
                };

                var elicitResult = await mcpServer.ElicitAsync(elicitParams, cancellationToken);
                var confirmed = elicitResult.IsAccepted &&
                    elicitResult.Content is not null &&
                    elicitResult.Content.TryGetValue("confirm", out var confirmVal) &&
                    confirmVal.ValueKind == JsonValueKind.True;

                if (confirmed)
                {
                    LogConfirmationApprovedViaElicitation(logger, categoryName);
                    return (true, null);
                }

                return (false, new QuerynResponse
                {
                    Status = "cancelled",
                    Classification = categoryName,
                    RequiresConfirmation = true,
                    DetectedKeywords = classification.DetectedKeywords,
                    ConfirmationQuestion = question,
                    Message = "Execução cancelada: a confirmação de certeza não foi aprovada pelo usuário.",
                });
            }
            catch (McpException)
            {
                // Client did not support form elicitation; fall back to two-step confirmation token.
            }
        }

        var ticket = confirmationStore.Issue(sql, classification.Category);
        LogConfirmationRequested(logger, categoryName);

        return (false, new QuerynResponse
        {
            Status = "confirmation_required",
            Classification = categoryName,
            RequiresConfirmation = true,
            DetectedKeywords = classification.DetectedKeywords,
            ConfirmationQuestion = question,
            ConfirmationToken = ticket.Token,
            ConfirmationExpiresAtUtc = ticket.ExpiresAtUtc,
            Message = "Este comando exige confirmação explícita de certeza antes de ser executado.",
            Instructions = BuildConfirmationInstructions(question, ticket.Token),
        });
    }

    private static string BuildConfirmationInstructions(string question, string token) =>
        $"Apresente o comando SQL ao usuário e pergunte: \"{question}\" " +
        $"Somente após o usuário confirmar explicitamente, chame novamente a ferramenta 'Queryn' enviando exatamente o mesmo 'sql' e 'confirmationToken': \"{token}\".";

    private static string FormatCategory(SqlSafetyCategory category) =>
        category switch
        {
            SqlSafetyCategory.Safe => "SAFE",
            SqlSafetyCategory.Delete => "DELETE",
            SqlSafetyCategory.Drop => "DROP",
            SqlSafetyCategory.Administrative => "ADMINISTRATIVE",
            _ => "INVALID",
        };

    private static string Serialize(QuerynResponse response) =>
        JsonSerializer.Serialize(response, _jsonOptions);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Queryn requested user confirmation for {Category} SQL command.")]
    private static partial void LogConfirmationRequested(ILogger logger, string category);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Queryn confirmation approved via single-use token for {Category} SQL command.")]
    private static partial void LogConfirmationApprovedViaToken(ILogger logger, string category);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Queryn confirmation approved via MCP elicitation for {Category} SQL command.")]
    private static partial void LogConfirmationApprovedViaElicitation(ILogger logger, string category);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Queryn encountered PostgreSQL error with SQLSTATE {SqlState}.")]
    private static partial void LogPostgresExecutionError(ILogger logger, string sqlState);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Queryn encountered execution error of type {ExceptionType}.")]
    private static partial void LogGeneralExecutionError(ILogger logger, string exceptionType);
}
