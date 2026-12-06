using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Tests.Common;
using Xunit;

namespace Api.Tests.Integration.Auth;

public class AuthTests : BaseIntegrationTest
{
    public AuthTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ShouldReturnUnauthorizedWithoutToken()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("pets");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ShouldAllowAuthenticatedRequest()
    {
        var response = await Client.GetAsync("pets");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ShouldReturnForbiddenForNonStaffOnStaffEndpoint()
    {
        using var factory = Factory.WithTestAuth("");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new
            AuthenticationHeaderValue(TestAuthHandler.SchemeName);

        var response = await client.GetAsync("owners");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowGenericStaffRole()
    {
        using var factory = Factory.WithTestAuth("Staff");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new
            AuthenticationHeaderValue(TestAuthHandler.SchemeName);

        var response = await client.GetAsync("pets");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
