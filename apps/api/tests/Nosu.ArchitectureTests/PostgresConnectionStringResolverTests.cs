using Microsoft.Extensions.Configuration;
using Nosu.BuildingBlocks.Infrastructure.Persistence;
using Npgsql;
using Shouldly;
using Xunit;

namespace Nosu.ArchitectureTests;

public sealed class PostgresConnectionStringResolverTests
{
    private const string _sampleNeonTemplate =
        "postgresql://neondb_owner:{senha}@ep-winter-scene-beio8fhx-pooler.c-9.us-east-2.aws.neon.tech/neondb?sslmode=require&channel_binding=require";

    [Fact]
    public void Resolve_WhenNeonUriContainsSenhaPlaceholder_BuildsExpectedConnectionString()
    {
        const string secretPassword = "p@ss:w/rd?with#special&chars%";

        var resolved = PostgresConnectionStringResolver.Resolve(
            _sampleNeonTemplate,
            environmentReader: _ => secretPassword);

        var parsed = new NpgsqlConnectionStringBuilder(resolved);
        parsed.Host.ShouldBe("ep-winter-scene-beio8fhx-pooler.c-9.us-east-2.aws.neon.tech");
        parsed.Database.ShouldBe("neondb");
        parsed.Username.ShouldBe("neondb_owner");
        parsed.Password.ShouldBe(secretPassword);
        parsed.SslMode.ShouldBe(SslMode.Require);
        parsed.ChannelBinding.ShouldBe(ChannelBinding.Require);
    }

    [Fact]
    public void Resolve_WhenKeyValueFormatContainsPlaceholder_ReplacesPasswordSafely()
    {
        const string template =
            "Host=ep-example-pooler.us-east-2.aws.neon.tech;Database=neondb;Username=neondb_owner;Password={senha};Ssl Mode=Require;Channel Binding=Require";

        var resolved = PostgresConnectionStringResolver.Resolve(
            template,
            environmentReader: _ => "secret-123");

        var parsed = new NpgsqlConnectionStringBuilder(resolved);
        parsed.Username.ShouldBe("neondb_owner");
        parsed.Password.ShouldBe("secret-123");
        parsed.SslMode.ShouldBe(SslMode.Require);
        parsed.ChannelBinding.ShouldBe(ChannelBinding.Require);
    }

    [Fact]
    public void Resolve_WhenPasswordVariableIsMissing_ThrowsWithoutExposingTemplate()
    {
        var exception = Should.Throw<InvalidOperationException>(() =>
            PostgresConnectionStringResolver.Resolve(
                _sampleNeonTemplate,
                environmentReader: _ => null));

        exception.Message.ShouldContain(PostgresConnectionStringResolver.DefaultPasswordEnvironmentVariable);
        exception.Message.ShouldNotContain("ep-winter-scene-beio8fhx-pooler");
    }

    [Fact]
    public void TryResolve_WhenPasswordVariableIsMissing_ReturnsFalse()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Nosu"] = _sampleNeonTemplate,
            })
            .Build();

        var ok = PostgresConnectionStringResolver.TryResolve(
            configuration,
            out var connectionString,
            environmentReader: _ => null);

        ok.ShouldBeFalse();
        connectionString.ShouldBeNull();
    }
}
