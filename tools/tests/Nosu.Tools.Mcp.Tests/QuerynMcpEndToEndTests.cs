using System.IO.Pipelines;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nosu.Tools.Mcp.Configuration;
using Nosu.Tools.Mcp.Tools.Queryn;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Nosu.Tools.Mcp.Tests;

public sealed class QuerynMcpEndToEndTests
{
    [Fact]
    public async Task McpProtocol_ListTools_ExposesQuerynTool()
    {
        var executor = Substitute.For<IQuerynExecutor>();
        await using var harness = await McpTestHarness.StartAsync(executor, cancellationToken: TestContext.Current.CancellationToken);

        var tools = await harness.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        tools.ShouldContain(t => t.Name == "Queryn");
    }

    [Fact]
    public async Task McpProtocol_WhenSelectOrUpdate_ExecutesFreelyWithoutConfirmation()
    {
        var executor = Substitute.For<IQuerynExecutor>();
        executor
            .ExecuteAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(new QueryExecutionOutput(
                DurationMs: 4,
                RecordsAffected: 1,
                ResultSets: []));

        await using var harness = await McpTestHarness.StartAsync(executor, cancellationToken: TestContext.Current.CancellationToken);

        var result = await harness.Client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?>
            {
                ["sql"] = "UPDATE sample_items SET status = 'Completed' WHERE id = '1'",
            },
            cancellationToken: TestContext.Current.CancellationToken);

        var payload = ParseToolTextJson(result);
        payload.GetProperty("status").GetString().ShouldBe("executed");
        payload.GetProperty("requiresConfirmation").GetBoolean().ShouldBeFalse();

        await executor.Received(1).ExecuteAsync(
            "UPDATE sample_items SET status = 'Completed' WHERE id = '1'",
            null,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task McpProtocol_WhenDeleteWithoutElicitation_RequiresConfirmationTokenBeforeExecuting()
    {
        var executor = Substitute.For<IQuerynExecutor>();
        executor
            .ExecuteAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(new QueryExecutionOutput(
                DurationMs: 5,
                RecordsAffected: 2,
                ResultSets: []));

        await using var harness = await McpTestHarness.StartAsync(executor, cancellationToken: TestContext.Current.CancellationToken);
        const string deleteSql = "DELETE FROM sample_items WHERE is_archived = true";

        // First call without token must NOT execute; it returns the confirmation question and token.
        var initialResult = await harness.Client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?>
            {
                ["sql"] = deleteSql,
            },
            cancellationToken: TestContext.Current.CancellationToken);

        var initialJson = ParseToolTextJson(initialResult);
        initialJson.GetProperty("status").GetString().ShouldBe("confirmation_required");
        initialJson.GetProperty("classification").GetString().ShouldBe("DELETE");
        initialJson.GetProperty("requiresConfirmation").GetBoolean().ShouldBeTrue();
        var question = initialJson.GetProperty("confirmationQuestion").GetString();
        question.ShouldNotBeNull();
        question.ShouldContain("Tem certeza");

        var token = initialJson.GetProperty("confirmationToken").GetString();
        token.ShouldNotBeNullOrWhiteSpace();

        await executor.DidNotReceive().ExecuteAsync(
            Arg.Any<string>(),
            Arg.Any<int?>(),
            Arg.Any<CancellationToken>());

        // Second call with the issued token executes the DELETE command.
        var confirmedResult = await harness.Client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?>
            {
                ["sql"] = deleteSql,
                ["confirmationToken"] = token,
            },
            cancellationToken: TestContext.Current.CancellationToken);

        var confirmedJson = ParseToolTextJson(confirmedResult);
        confirmedJson.GetProperty("status").GetString().ShouldBe("executed");
        confirmedJson.GetProperty("recordsAffected").GetInt32().ShouldBe(2);

        await executor.Received(1).ExecuteAsync(
            deleteSql,
            null,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task McpProtocol_WhenDropWithClientElicitation_PromptsUserAndRespectsApprovalAndDecline()
    {
        var executor = Substitute.For<IQuerynExecutor>();
        executor
            .ExecuteAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(new QueryExecutionOutput(
                DurationMs: 3,
                RecordsAffected: -1,
                ResultSets: []));

        var approveElicitation = false;
        string? capturedPrompt = null;

        var clientOptions = new McpClientOptions
        {
            Capabilities = new ClientCapabilities
            {
                Elicitation = new ElicitationCapability
                {
                    Form = new FormElicitationCapability(),
                },
            },
            Handlers = new McpClientHandlers
            {
                ElicitationHandler = (request, _) =>
                {
                    capturedPrompt = request?.Message;
                    if (!approveElicitation)
                    {
                        return ValueTask.FromResult(new ElicitResult
                        {
                            Action = "decline",
                        });
                    }

                    return ValueTask.FromResult(new ElicitResult
                    {
                        Action = "accept",
                        Content = new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                        {
                            ["confirm"] = JsonDocument.Parse("true").RootElement.Clone(),
                        },
                    });
                },
            },
        };

        await using var harness = await McpTestHarness.StartAsync(
            executor,
            clientOptions,
            TestContext.Current.CancellationToken);

        const string dropSql = "DROP TABLE IF EXISTS obsolete_e2e_artifacts";

        // 1) User declines confirmation -> cancelled, executor not called.
        var declinedResult = await harness.Client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?> { ["sql"] = dropSql },
            cancellationToken: TestContext.Current.CancellationToken);

        var declinedJson = ParseToolTextJson(declinedResult);
        declinedJson.GetProperty("status").GetString().ShouldBe("cancelled");
        capturedPrompt.ShouldNotBeNull();
        capturedPrompt.ShouldContain("Tem certeza");
        await executor.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>());

        // 2) User accepts confirmation -> executed.
        approveElicitation = true;
        var acceptedResult = await harness.Client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?> { ["sql"] = dropSql },
            cancellationToken: TestContext.Current.CancellationToken);

        var acceptedJson = ParseToolTextJson(acceptedResult);
        acceptedJson.GetProperty("status").GetString().ShouldBe("executed");
        await executor.Received(1).ExecuteAsync(dropSql, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task McpProtocol_LiveNeonQuery_WhenPostgreConnStringPassIsSet_ExecutesSelectSuccessfully()
    {
        var password = PostgresConnectionResolver.ReadPasswordFromEnvironment();
        Assert.SkipWhen(
            string.IsNullOrEmpty(password),
            $"Environment variable '{PostgresConnectionResolver.DefaultPasswordEnvironmentVariable}' is not configured.");

        await using var harness = await McpTestHarness.StartAsync(
            customExecutor: null,
            cancellationToken: TestContext.Current.CancellationToken);

        var result = await harness.Client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?>
            {
                ["sql"] = "SELECT current_database() AS db_name, current_user AS db_user, 42 AS e2e_probe;",
            },
            cancellationToken: TestContext.Current.CancellationToken);

        var payload = ParseToolTextJson(result);
        payload.GetProperty("status").GetString().ShouldBe("executed");
        payload.GetProperty("classification").GetString().ShouldBe("SAFE");

        var firstSet = payload.GetProperty("resultSets")[0];
        firstSet.GetProperty("rowCount").GetInt32().ShouldBe(1);

        var firstRow = firstSet.GetProperty("rows")[0];
        firstRow.GetProperty("db_name").GetString().ShouldBe("neondb");
        firstRow.GetProperty("db_user").GetString().ShouldBe("neondb_owner");
        firstRow.GetProperty("e2e_probe").GetInt32().ShouldBe(42);
    }

    [Fact]
    public async Task StdioProcess_WhenLaunchedAsExecutable_QueriesNeonAndEnforcesConfirmation()
    {
        var password = PostgresConnectionResolver.ReadPasswordFromEnvironment();
        Assert.SkipWhen(
            string.IsNullOrEmpty(password),
            $"Environment variable '{PostgresConnectionResolver.DefaultPasswordEnvironmentVariable}' is not configured.");

        var executableName = OperatingSystem.IsWindows() ? "Nosu.Tools.Mcp.exe" : "Nosu.Tools.Mcp";
        var executablePath = Path.Combine(AppContext.BaseDirectory, executableName);
        File.Exists(executablePath).ShouldBeTrue();

        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "nosu-tools-stdio-test",
            Command = executablePath,
            WorkingDirectory = AppContext.BaseDirectory,
        });

        await using var client = await McpClient.CreateAsync(
            transport,
            cancellationToken: TestContext.Current.CancellationToken);

        var tools = await client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);
        tools.ShouldContain(t => t.Name == "Queryn");

        var selectResult = await client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?>
            {
                ["sql"] = "SELECT current_database() AS db_name, current_schema() AS schema_name;",
            },
            cancellationToken: TestContext.Current.CancellationToken);

        var selectJson = ParseToolTextJson(selectResult);
        selectJson.GetProperty("status").GetString().ShouldBe("executed");
        selectJson.GetProperty("resultSets")[0]
            .GetProperty("rows")[0]
            .GetProperty("db_name")
            .GetString()
            .ShouldBe("neondb");

        var adminResult = await client.CallToolAsync(
            "Queryn",
            new Dictionary<string, object?>
            {
                ["sql"] = "ALTER SYSTEM SET work_mem = '8MB';",
            },
            cancellationToken: TestContext.Current.CancellationToken);

        var adminJson = ParseToolTextJson(adminResult);
        adminJson.GetProperty("status").GetString().ShouldBe("confirmation_required");
        adminJson.GetProperty("classification").GetString().ShouldBe("ADMINISTRATIVE");
        adminJson.GetProperty("requiresConfirmation").GetBoolean().ShouldBeTrue();
    }

    private static JsonElement ParseToolTextJson(CallToolResult result)
    {
        var textBlock = result.Content.OfType<TextContentBlock>().FirstOrDefault();
        textBlock.ShouldNotBeNull();
        result.IsError.ShouldNotBe(true, textBlock.Text);
        using var doc = JsonDocument.Parse(textBlock.Text);
        return doc.RootElement.Clone();
    }

    private sealed class McpTestHarness(
        ServiceProvider serviceProvider,
        Task serverRunTask,
        CancellationTokenSource serverCts,
        McpClient client)
        : IAsyncDisposable
    {
        public McpClient Client { get; } = client;

        public static async Task<McpTestHarness> StartAsync(
            IQuerynExecutor? customExecutor,
            McpClientOptions? clientOptions = null,
            CancellationToken cancellationToken = default)
        {
            var clientToServer = new Pipe();
            var serverToClient = new Pipe();

            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddEnvironmentVariables()
                .Build();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddNosuMcpToolModules(configuration);

            if (customExecutor is not null)
            {
                services.AddSingleton(customExecutor);
            }

            services
                .AddMcpServer()
                .WithStreamServerTransport(
                    clientToServer.Reader.AsStream(),
                    serverToClient.Writer.AsStream())
                .WithToolsFromAssembly(typeof(NosuMcpServiceCollectionExtensions).Assembly);

            var provider = services.BuildServiceProvider();
            var server = provider.GetRequiredService<ModelContextProtocol.Server.McpServer>();

            var serverCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var serverRunTask = server.RunAsync(serverCts.Token);

            var transport = new StreamClientTransport(
                clientToServer.Writer.AsStream(),
                serverToClient.Reader.AsStream());

            var client = await McpClient.CreateAsync(
                transport,
                clientOptions: clientOptions,
                cancellationToken: cancellationToken);

            return new McpTestHarness(provider, serverRunTask, serverCts, client);
        }

        public async ValueTask DisposeAsync()
        {
            await Client.DisposeAsync();
            await serverCts.CancelAsync();

            try
            {
                await serverRunTask;
            }
            catch (OperationCanceledException)
            {
                // Expected during shutdown.
            }

            serverCts.Dispose();
            await serviceProvider.DisposeAsync();
        }
    }
}
