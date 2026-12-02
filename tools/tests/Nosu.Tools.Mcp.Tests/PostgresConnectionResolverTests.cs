using Nosu.Tools.Mcp.Configuration;
using Npgsql;
using Shouldly;
using Xunit;

namespace Nosu.Tools.Mcp.Tests;

public sealed class PostgresConnectionResolverTests
{
    private const string _neonUriTemplate =
        "postgresql://neondb_owner:{senha}@ep-winter-scene-beio8fhx-pooler.c-9.us-east-2.aws.neon.tech/nosudb?sslmode=require&channel_binding=require";

    [Fact]
    public void Resolve_WhenUriUsesSenhaPlaceholder_ProducesValidNpgsqlConnectionString()
    {
        const string password = "Complex@Pass:word/With?Special#Chars&123%";

        var resolved = PostgresConnectionResolver.Resolve(
            _neonUriTemplate,
            environmentReader: _ => password);

        var builder = new NpgsqlConnectionStringBuilder(resolved);
        builder.Host.ShouldBe("ep-winter-scene-beio8fhx-pooler.c-9.us-east-2.aws.neon.tech");
        builder.Database.ShouldBe("nosudb");
        builder.Username.ShouldBe("neondb_owner");
        builder.Password.ShouldBe(password);
        builder.SslMode.ShouldBe(SslMode.Require);
        builder.ChannelBinding.ShouldBe(ChannelBinding.Require);
    }

    [Fact]
    public void Resolve_WhenPasswordEnvVarIsUnset_ThrowsSafeErrorWithoutHostLeak()
    {
        var error = Should.Throw<InvalidOperationException>(() =>
            PostgresConnectionResolver.Resolve(
                _neonUriTemplate,
                environmentReader: _ => null));

        error.Message.ShouldContain(PostgresConnectionResolver.DefaultPasswordEnvironmentVariable);
        error.Message.ShouldNotContain("ep-winter-scene-beio8fhx-pooler");
    }
}
