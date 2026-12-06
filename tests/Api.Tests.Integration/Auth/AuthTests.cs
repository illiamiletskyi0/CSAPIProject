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
        // Arrange
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("pets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ShouldAllowAuthenticatedRequest()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync("pets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ShouldReturnForbiddenForNonStaffOnStaffEndpoint()
    {
        // Arrange
        using var factory = Factory.WithTestAuth("");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new
            AuthenticationHeaderValue(TestAuthHandler.SchemeName);

        // Act
        var response = await client.GetAsync("owners");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowGenericStaffRole()
    {
        // Arrange
        using var factory = Factory.WithTestAuth("Staff");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new
            AuthenticationHeaderValue(TestAuthHandler.SchemeName);

        // Act
        var response = await client.GetAsync("pets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
