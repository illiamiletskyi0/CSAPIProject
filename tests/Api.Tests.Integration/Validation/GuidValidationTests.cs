using System.Net;
using FluentAssertions;
using Tests.Common;
using Xunit;

namespace Api.Tests.Integration.Validation;

public class GuidValidationTests : BaseIntegrationTest
{
    public GuidValidationTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ShouldRejectEmptyPetId()
    {
        var response = await Client.GetAsync($"pets/{Guid.Empty}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldRejectEmptyOwnerId()
    {
        var response = await Client.GetAsync($"owners/{Guid.Empty}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldRejectEmptyPetCategoryId()
    {
        var response = await Client.GetAsync($"pet-categories/{Guid.Empty}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldRejectEmptyImageId()
    {
        var response = await Client.GetAsync($"images/{Guid.Empty}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
