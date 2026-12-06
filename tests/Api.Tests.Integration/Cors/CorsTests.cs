using System.Net.Http;
using FluentAssertions;
using Tests.Common;
using Xunit;

namespace Api.Tests.Integration.Cors;

public class CorsTests : BaseIntegrationTest
{
    public CorsTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ShouldAllowConfiguredOrigin()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "pets");
        request.Headers.Add("Origin", "http://localhost:3000");

        // Act
        var response = await Client.SendAsync(request);

        // Assert
        response.Headers
            .GetValues("Access-Control-Allow-Origin")
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be("http://localhost:3000");
    }

    [Fact]
    public async Task ShouldNotAllowUnconfiguredOrigin()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "pets");
        request.Headers.Add("Origin", "https://evil.example");

        // Act
        var response = await Client.SendAsync(request);

        // Assert
        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }
}
