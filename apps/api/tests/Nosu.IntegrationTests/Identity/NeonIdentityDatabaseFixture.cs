using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Infrastructure.Persistence;
using Nosu.BuildingBlocks.Presentation.Authorization;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Infrastructure.Persistence;
using Nosu.Modules.Identity.Presentation;
using Nosu.SharedKernel;
using Npgsql;
using Xunit;

namespace Nosu.IntegrationTests.Identity;

[CollectionDefinition(Name)]
public sealed class NeonIdentityCollectionDefinition : ICollectionFixture<NeonIdentityDatabaseFixture>
{
    public const string Name = "NeonIdentity";
}

public sealed class NeonIdentityDatabaseFixture : IAsyncLifetime
{
    private const string _testDbPrefix = "nosu_test_";
    private string? _adminConnectionString;
    private string? _testDatabaseName;

    public bool IsConfigured { get; private set; }

    public string TestConnectionString { get; private set; } = string.Empty;

    public string RepositoryRoot { get; } = FindRepositoryRoot();

    public async ValueTask InitializeAsync()
    {
        var apiDir = Path.Combine(RepositoryRoot, "apps", "api", "src", "Nosu.Api");

        var config = new ConfigurationBuilder()
            .SetBasePath(apiDir)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        if (!PostgresConnectionStringResolver.TryResolve(config, out var resolved) ||
            string.IsNullOrWhiteSpace(resolved))
        {
            IsConfigured = false;
            return;
        }

        var adminBuilder = new NpgsqlConnectionStringBuilder(resolved)
        {
            Pooling = false,
        };

        if (!string.IsNullOrWhiteSpace(adminBuilder.Host) &&
            adminBuilder.Host.Contains("-pooler.", StringComparison.OrdinalIgnoreCase))
        {
            adminBuilder.Host = adminBuilder.Host.Replace("-pooler.", ".", StringComparison.OrdinalIgnoreCase);
        }

        _adminConnectionString = adminBuilder.ConnectionString;
        _testDatabaseName = $"{_testDbPrefix}{Guid.NewGuid():N}"[..24];

        await CleanupStaleTestDatabasesAsync(_adminConnectionString);

        await using (var adminConn = new NpgsqlConnection(_adminConnectionString))
        {
            await adminConn.OpenAsync();
            await using var createCmd = new NpgsqlCommand(
                $"CREATE DATABASE \"{_testDatabaseName}\";",
                adminConn);
            await createCmd.ExecuteNonQueryAsync();
        }

        var testBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = _testDatabaseName,
            Pooling = true,
            MaxPoolSize = 10,
        };
        TestConnectionString = testBuilder.ConnectionString;

        var dbOptionsBuilder = new DbContextOptionsBuilder<IdentityDbContext>();
        dbOptionsBuilder.UseNosuNpgsql(TestConnectionString, IdentityDbContext.SchemaName);

        await using (var dbContext = new IdentityDbContext(dbOptionsBuilder.Options, new EmptyHouseholdContext()))
        {
            await dbContext.Database.MigrateAsync();
        }

        IsConfigured = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(_adminConnectionString) ||
            string.IsNullOrWhiteSpace(_testDatabaseName))
        {
            return;
        }

        NpgsqlConnection.ClearAllPools();

        try
        {
            await using var adminConn = new NpgsqlConnection(_adminConnectionString);
            await adminConn.OpenAsync();
            await DropDatabaseForceAsync(adminConn, _testDatabaseName);
        }
        catch (NpgsqlException)
        {
            // Best-effort cleanup; stale databases are also swept on the next fixture startup.
        }
    }

    public IdentityApiFactory CreateApiFactory(FakeTimeProvider? timeProvider = null) =>
        new(TestConnectionString, timeProvider ?? new FakeTimeProvider(new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero)));

    public IdentityDbContext CreateDbContext()
    {
        var optionsBuilder = new DbContextOptionsBuilder<IdentityDbContext>();
        optionsBuilder.UseNosuNpgsql(TestConnectionString, IdentityDbContext.SchemaName);
        return new IdentityDbContext(optionsBuilder.Options, new EmptyHouseholdContext());
    }

    private static async Task CleanupStaleTestDatabasesAsync(string adminConnectionString)
    {
        try
        {
            await using var adminConn = new NpgsqlConnection(adminConnectionString);
            await adminConn.OpenAsync();

            var staleNames = new List<string>();
            await using (var listCmd = new NpgsqlCommand(
                "SELECT datname FROM pg_database WHERE datname LIKE 'nosu_test_%' AND datistemplate = false;",
                adminConn))
            await using (var reader = await listCmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    staleNames.Add(reader.GetString(0));
                }
            }

            foreach (var name in staleNames)
            {
                await DropDatabaseForceAsync(adminConn, name);
            }
        }
        catch (NpgsqlException)
        {
            // Ignore cleanup failures for stale databases.
        }
    }

    private static async Task DropDatabaseForceAsync(NpgsqlConnection adminConn, string databaseName)
    {
        await using (var terminateCmd = new NpgsqlCommand(
            "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @name AND pid <> pg_backend_pid();",
            adminConn))
        {
            terminateCmd.Parameters.AddWithValue("name", databaseName);
            await terminateCmd.ExecuteNonQueryAsync();
        }

        await using var dropCmd = new NpgsqlCommand(
            $"DROP DATABASE IF EXISTS \"{databaseName}\";",
            adminConn);
        await dropCmd.ExecuteNonQueryAsync();
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "pnpm-workspace.yaml")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root containing pnpm-workspace.yaml.");
    }

    private sealed class EmptyHouseholdContext : IHouseholdContext
    {
        public bool HasHousehold => false;

        public HouseholdId? HouseholdId => null;

        public HouseholdId RequiredHouseholdId => throw new InvalidOperationException();
    }
}

public sealed class IdentityApiFactory(
    string connectionString,
    FakeTimeProvider timeProvider)
    : WebApplicationFactory<Program>
{
    public const string TestSigningKey =
        "nosu-integration-test-jwt-signing-key-with-at-least-64-bytes-entropy!!";

    public FakeTimeProvider Clock { get; } = timeProvider;

    public TestPasswordResetEmailSink EmailSink { get; } = new();

    public HttpClient CreateHttpsClient(bool handleCookies = true, bool includeCsrfHeader = true)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = handleCookies,
            AllowAutoRedirect = false,
        });

        if (includeCsrfHeader)
        {
            client.DefaultRequestHeaders.Add(
                CookieCsrfEndpointFilter.ClientHeaderName,
                CookieCsrfEndpointFilter.ExpectedClientHeaderValue);
        }

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Nosu", connectionString);
        builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("Jwt:Issuer", "nosu-api");
        builder.UseSetting("Jwt:Audience", "nosu-app");
        builder.UseSetting("Identity:PasswordHashing:MemorySizeKiB", "1024");
        builder.UseSetting("Identity:PasswordHashing:Iterations", "1");
        builder.UseSetting("Identity:PasswordHashing:DegreeOfParallelism", "1");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<IPasswordResetEmailSender>();
            services.AddSingleton<IPasswordResetEmailSender>(EmailSink);
            services.AddTransient<IEndpoint, AdminPermissionProbeEndpoint>();
        });
    }

    public sealed record CapturedResetEmail(
        string RecipientEmail,
        string DisplayName,
        string RawResetToken,
        DateTimeOffset ExpiresAt);

    public sealed class TestPasswordResetEmailSink : IPasswordResetEmailSender
    {
        private readonly ConcurrentQueue<CapturedResetEmail> _messages = new();

        public IReadOnlyList<CapturedResetEmail> Messages => _messages.ToArray();

        public Task SendPasswordResetAsync(
            string recipientEmail,
            string displayName,
            string rawResetToken,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default)
        {
            _messages.Enqueue(new CapturedResetEmail(recipientEmail, displayName, rawResetToken, expiresAt));
            return Task.CompletedTask;
        }
    }

    private sealed class AdminPermissionProbeEndpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/v1/test-admin-probe", () => TypedResults.Ok(new { Authorized = true }))
                .RequirePermission("identity.users.read")
                .ExcludeFromDescription();
        }
    }
}
