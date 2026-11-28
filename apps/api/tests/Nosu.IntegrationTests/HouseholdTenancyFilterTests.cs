using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Nosu.SharedKernel;
using Shouldly;
using Xunit;

namespace Nosu.IntegrationTests;

public sealed class HouseholdTenancyFilterTests
{
    [Fact]
    public async Task HouseholdRoute_WhenUnauthenticated_Returns401Unauthorized()
    {
        await using var factory = new NosuApiWebApplicationFactory();
        using var client = factory.CreateClient();
        var householdId = HouseholdId.New();

        var response = await client.GetAsync(
            $"/api/v1/households/{householdId}/probe",
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task HouseholdRoute_WhenUserBelongsToDifferentHousehold_Returns404ProblemDetails()
    {
        await using var factory = new NosuApiWebApplicationFactory();
        var userId = UserId.New();
        var householdA = HouseholdId.New();
        var householdB = HouseholdId.New();
        factory.GrantMembership(userId, householdA);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            NosuApiWebApplicationFactory.TestUserIdHeader,
            userId.ToString());

        var response = await client.GetAsync(
            $"/api/v1/households/{householdB}/probe",
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(404);
        problem.Title.ShouldBe("Households.NotFound");
    }

    [Fact]
    public async Task HouseholdRoute_WhenUserIsActiveMember_PopulatesContextAndReturns200()
    {
        await using var factory = new NosuApiWebApplicationFactory();
        var userId = UserId.New();
        var householdId = HouseholdId.New();
        factory.GrantMembership(userId, householdId);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            NosuApiWebApplicationFactory.TestUserIdHeader,
            userId.ToString());

        var response = await client.GetAsync(
            $"/api/v1/households/{householdId}/probe",
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        content.ShouldContain(householdId.Value.ToString());
    }
}
