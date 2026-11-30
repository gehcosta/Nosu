using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Nosu.SharedKernel;

namespace Nosu.IntegrationTests;

public sealed class NosuApiWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestAuthScheme = "TestScheme";
    public const string TestUserIdHeader = "X-Test-User-Id";

    private readonly HashSet<(Guid UserId, Guid HouseholdId)> _memberships = [];

    public void GrantMembership(UserId userId, HouseholdId householdId) =>
        _memberships.Add((userId.Value, householdId.Value));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:SigningKey", "nosu-test-signing-key-at-least-32-bytes-long-001");

        builder.ConfigureServices(services =>
        {
            services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthScheme;
                    options.DefaultChallengeScheme = TestAuthScheme;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthScheme, _ => { });

            services.RemoveAll<IHouseholdMembershipVerifier>();
            services.AddScoped<IHouseholdMembershipVerifier>(_ =>
                new InMemoryHouseholdMembershipVerifier(_memberships));

            services.AddTransient<IEndpoint, TestHouseholdProbeEndpoint>();
        });
    }

    private sealed class InMemoryHouseholdMembershipVerifier(
        HashSet<(Guid UserId, Guid HouseholdId)> memberships)
        : IHouseholdMembershipVerifier
    {
        public Task<bool> IsActiveMemberAsync(
            UserId userId,
            HouseholdId householdId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(memberships.Contains((userId.Value, householdId.Value)));
    }

    private sealed class TestHouseholdProbeEndpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.MapHouseholdGroup("probe");
            group.MapGet(string.Empty, (IHouseholdContext householdContext) =>
                TypedResults.Ok(new { HouseholdId = householdContext.RequiredHouseholdId.Value }))
                .ExcludeFromDescription();
        }
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(TestUserIdHeader, out var rawUserId) ||
                !Guid.TryParse(rawUserId.ToString(), out var userId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new[]
            {
                new Claim("sub", userId.ToString()),
                new Claim("email", "resident@nosu.local"),
            };

            var identity = new ClaimsIdentity(claims, TestAuthScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, TestAuthScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
