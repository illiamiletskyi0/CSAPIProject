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
        // Arrange
        // Act
        var response = await Client.GetAsync($"pets/{Guid.Empty}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKey("id");
    }

    [Fact]
    public async Task ShouldReturnValidationProblemDetailsForInvalidRequest()
    {
        // Arrange
        var request = new CreatePetDto(
            Guid.NewGuid(),
            "123456789",
            "Friendly and playful dog",
            "Fluffy",
            Species.Dog,
            0,
            CategoryIds: [Guid.NewGuid()],
            Title: "PET-INVALID-AGE");

        // Act
        var response = await Client.PostAsJsonAsync("pets", request, JsonOptions);

        // Assert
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
        // Arrange
        var request = new CreatePetDto(
            Guid.NewGuid(),
            "123456789",
            "Friendly and playful dog",
            "Fluffy",
            Species.Dog,
            1,
            CategoryIds: [Guid.NewGuid()],
            Title: title);

        // Act
        var response = await Client.PostAsJsonAsync("pets", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKey("Title");
    }

    [Theory]
    [InlineData(" ab ")]
    [InlineData("  a  ")]
    public async Task ShouldRejectTitleThatIsTooShortAfterTrim(string title)
    {
        // Arrange
        var request = new CreatePetDto(
            Guid.NewGuid(),
            "123456789",
            "Friendly and playful dog",
            "Fluffy",
            Species.Dog,
            1,
            CategoryIds: [Guid.NewGuid()],
            Title: title);

        // Act
        var response = await Client.PostAsJsonAsync("pets", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKey("Title");
    }

    [Fact]
    public async Task ShouldRejectPetWithoutTitle()
    {
        // Arrange
        var request = new
        {
            OwnerId = Guid.NewGuid(),
            MicrochipId = "123456789",
            Description = "Friendly and playful dog",
            Name = "Fluffy",
            Species = "Dog",
            AgeYears = 1,
            CategoryIds = new[] { Guid.NewGuid() }
        };

        // Act
        var response = await Client.PostAsJsonAsync("pets", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldRejectEmptyOwnerId()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"owners/{Guid.Empty}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldRejectEmptyPetCategoryId()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"pet-categories/{Guid.Empty}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldRejectEmptyImageId()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"images/{Guid.Empty}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
