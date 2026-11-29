using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Nosu.BuildingBlocks.Infrastructure.Persistence;
using Npgsql;
using Shouldly;
using Xunit;

namespace Nosu.IntegrationTests;

public sealed class PostgresConnectionIntegrationTests : IClassFixture<NosuApiWebApplicationFactory>
{
    private readonly NosuApiWebApplicationFactory _factory;

    public PostgresConnectionIntegrationTests(NosuApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task OpenConnectionAsync_WhenPostgreConnStringPassIsSet_ConnectsToNeonDatabase()
    {
        var password = PostgresConnectionStringResolver.ReadPasswordFromEnvironment();
        Assert.SkipWhen(
            string.IsNullOrEmpty(password),
            $"Environment variable '{PostgresConnectionStringResolver.DefaultPasswordEnvironmentVariable}' is not configured.");

        var dataSource = _factory.Services.GetService<NpgsqlDataSource>();
        dataSource.ShouldNotBeNull();

        await using var connection = await dataSource.OpenConnectionAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT current_database(), current_user, version();",
            connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        (await reader.ReadAsync(TestContext.Current.CancellationToken)).ShouldBeTrue();
        reader.GetString(0).ShouldBe("neondb");
        reader.GetString(1).ShouldBe("neondb_owner");
        reader.GetString(2).ShouldContain("PostgreSQL");
    }

    [Fact]
    public async Task GetReadinessHealth_WhenPostgreConnStringPassIsSet_ReturnsHealthy()
    {
        var password = PostgresConnectionStringResolver.ReadPasswordFromEnvironment();
        Assert.SkipWhen(
            string.IsNullOrEmpty(password),
            $"Environment variable '{PostgresConnectionStringResolver.DefaultPasswordEnvironmentVariable}' is not configured.");

        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.ShouldBe("Healthy");
    }
}
