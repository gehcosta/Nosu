using System.Net;
using System.Net.Http.Json;
using Nosu.Api.SystemStatus;
using Shouldly;
using Xunit;

namespace Nosu.IntegrationTests;

public sealed class SystemEndpointsIntegrationTests : IClassFixture<NosuApiWebApplicationFactory>
{
    private readonly NosuApiWebApplicationFactory _factory;

    public SystemEndpointsIntegrationTests(NosuApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetHealth_WhenAnonymous_ReturnsHealthy()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.ShouldBe("Healthy");
    }

    [Fact]
    public async Task GetSystemStatus_WhenAnonymous_ReturnsStatusAndSecurityHeaders()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/status", TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<SystemStatusResponse>(
            cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-Id").ShouldBeTrue();
        response.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");

        payload.ShouldNotBeNull();
        payload.Status.ShouldBe("ok");
        payload.Version.ShouldBe("v1");
    }

    [Fact]
    public async Task GetOpenApiSpecification_InDevelopment_ContainsSystemStatusEndpoint()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        json.ShouldContain("/api/v1/status");
        json.ShouldContain("GetSystemStatus");
    }
}
