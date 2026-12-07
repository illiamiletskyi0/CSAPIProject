using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Tests.Common;
using Xunit;

namespace Api.Tests.Integration.Auth;

public class RoleAccessTests : BaseIntegrationTest
{
    public RoleAccessTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ShouldAllowManagerToManageOwnersAndVeterinarians()
    {
        // Arrange
        using var factory = Factory.WithTestAuth("Manager");
        using var client = CreateClient(factory);

        // Act
        var ownersResponse = await client.GetAsync("owners");
        var veterinariansResponse = await client.GetAsync("veterinarians");
        var createOwnerResponse = await client.PostAsJsonAsync(
            "owners",
            new { },
            JsonOptions);
        var createVeterinarianResponse = await client.PostAsJsonAsync(
            "veterinarians",
            new { },
            JsonOptions);

        // Assert
        ownersResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        veterinariansResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        createOwnerResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        createVeterinarianResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldAllowReceptionistToManageOwnersButOnlyViewVeterinarians()
    {
        // Arrange
        using var factory = Factory.WithTestAuth("Receptionist");
        using var client = CreateClient(factory);

        // Act
        var ownersResponse = await client.GetAsync("owners");
        var veterinariansResponse = await client.GetAsync("veterinarians");
        var createOwnerResponse = await client.PostAsJsonAsync(
            "owners",
            new { },
            JsonOptions);
        var createVeterinarianResponse = await client.PostAsJsonAsync(
            "veterinarians",
            new { },
            JsonOptions);

        // Assert
        ownersResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        veterinariansResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        createOwnerResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        createVeterinarianResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowVeterinarianToViewOwnersAndVeterinariansOnly()
    {
        // Arrange
        using var factory = Factory.WithTestAuth("Veterinarian");
        using var client = CreateClient(factory);

        // Act
        var ownersResponse = await client.GetAsync("owners");
        var veterinariansResponse = await client.GetAsync("veterinarians");
        var createOwnerResponse = await client.PostAsJsonAsync(
            "owners",
            new { },
            JsonOptions);
        var createVeterinarianResponse = await client.PostAsJsonAsync(
            "veterinarians",
            new { },
            JsonOptions);

        // Assert
        ownersResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        veterinariansResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        createOwnerResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        createVeterinarianResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldForbidOwnerFromStaffEndpoints()
    {
        // Arrange
        using var factory = Factory.WithTestAuth("");
        using var client = CreateClient(factory);

        // Act
        var ownersResponse = await client.GetAsync("owners");
        var veterinariansResponse = await client.GetAsync("veterinarians");

        // Assert
        ownersResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        veterinariansResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowAdminToManageOwnersAndVeterinarians()
    {
        // Arrange

        // Act
        var createOwnerResponse = await Client.PostAsJsonAsync(
            "owners",
            new { },
            JsonOptions);
        var createVeterinarianResponse = await Client.PostAsJsonAsync(
            "veterinarians",
            new { },
            JsonOptions);
        var ownersResponse = await Client.GetAsync("owners");
        var veterinariansResponse = await Client.GetAsync("veterinarians");

        // Assert
        ownersResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        veterinariansResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        createOwnerResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        createVeterinarianResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static HttpClient CreateClient(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new
            AuthenticationHeaderValue(TestAuthHandler.SchemeName);
        return client;
    }
}
