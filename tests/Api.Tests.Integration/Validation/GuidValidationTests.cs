using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Pets;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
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

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKey("id");
    }

    [Fact]
    public async Task ShouldReturnValidationProblemDetailsForInvalidRequest()
    {
        var request = new CreatePetDto(
            Guid.NewGuid(),
            "123456789",
            "Friendly and playful dog",
            "Fluffy",
            Species.Dog,
            0,
            true,
            CategoryIds: [Guid.NewGuid()]);

        var response = await Client.PostAsJsonAsync("pets", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Errors.Should().NotBeEmpty();
        problem.Errors.Keys.Should().Contain("AgeYears");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    public async Task ShouldRejectTitleThatIsPresentButInvalid(string title)
    {
        var request = new CreatePetDto(
            Guid.NewGuid(),
            "123456789",
            "Friendly and playful dog",
            "Fluffy",
            Species.Dog,
            1,
            true,
            CategoryIds: [Guid.NewGuid()],
            Title: title);

        var response = await Client.PostAsJsonAsync("pets", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKey("Title");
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
