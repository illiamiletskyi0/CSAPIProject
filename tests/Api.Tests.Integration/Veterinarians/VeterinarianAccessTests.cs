using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Veterinarians;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Veterinarians;
using Xunit;

namespace Api.Tests.Integration.Veterinarians;

public class VeterinarianAccessTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Veterinarian _linkedVeterinarian;
    private readonly Veterinarian _claimableVeterinarian;
    private readonly Veterinarian _otherLinkedVeterinarian;

    public VeterinarianAccessTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _linkedVeterinarian = VeterinariansTestData.LinkedTestVeterinarian();
        _claimableVeterinarian = VeterinariansTestData.ClaimableTestVeterinarian();
        _otherLinkedVeterinarian = VeterinariansTestData.OtherLinkedTestVeterinarian();
    }

    public async Task InitializeAsync()
    {
        await Context.Veterinarians.AddRangeAsync(
            _linkedVeterinarian,
            _claimableVeterinarian,
            _otherLinkedVeterinarian);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.ChangeTracker.Clear();
        Context.Veterinarians.RemoveRange(Context.Veterinarians);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldGetMyVeterinarian()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _linkedVeterinarian.Email!,
            _linkedVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync("veterinarians/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarian = await response.Content
            .ReadFromJsonAsync<VeterinarianDto>(JsonOptions);
        veterinarian.Should().NotBeNull();
        veterinarian!.Id.Should().Be(_linkedVeterinarian.Id.Value);
        veterinarian.Email.Should().Be(_linkedVeterinarian.Email);
    }

    [Fact]
    public async Task ShouldUpdateMyVeterinarian()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _linkedVeterinarian.Email!,
            _linkedVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);
        var request = new UpdateMyVeterinarianDto(
            "Dr. Linked Updated",
            "+380931119999",
            "Odesa, Updated Street",
            "Updated by veterinarian");

        // Act
        var response = await client.PutAsJsonAsync(
            "veterinarians/me",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarian = await response.Content
            .ReadFromJsonAsync<VeterinarianDto>(JsonOptions);
        veterinarian.Should().NotBeNull();
        veterinarian!.FullName.Should().Be(request.FullName);
        veterinarian.Email.Should().Be(_linkedVeterinarian.Email);

        var dbVeterinarian = await Context.Veterinarians
            .AsNoTracking()
            .SingleAsync(x => x.Id == _linkedVeterinarian.Id);
        dbVeterinarian.Phone.Should().Be(request.Phone);
        dbVeterinarian.ExternalUserId.Should().Be(_linkedVeterinarian.ExternalUserId);
    }

    [Fact]
    public async Task ShouldCreateMyVeterinarian()
    {
        // Arrange
        const string email = "new.vet@example.com";
        const string userId = "vet-new";

        using var factory = Factory.WithTestAuth("Veterinarian", email, userId);
        using var client = CreateClient(factory);
        var request = new CreateMyVeterinarianDto(
            "Dr. New Vet",
            "+380501118888",
            "Kyiv",
            "Created from the veterinarian account");

        // Act
        var response = await client.PostAsJsonAsync(
            "veterinarians/me",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var veterinarian = await response.Content
            .ReadFromJsonAsync<VeterinarianDto>(JsonOptions);
        veterinarian.Should().NotBeNull();
        veterinarian!.Email.Should().Be(email);

        var dbVeterinarian = await Context.Veterinarians
            .AsNoTracking()
            .SingleAsync(x => x.Id == new VeterinarianId(veterinarian.Id));
        dbVeterinarian.ExternalUserId.Should().Be(userId);
    }

    [Fact]
    public async Task ShouldClaimVeterinarianByEmail()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _claimableVeterinarian.Email!,
            "vet-claim");
        using var client = CreateClient(factory);

        // Act
        var response = await client.PostAsync("veterinarians/me/claim", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarian = await response.Content
            .ReadFromJsonAsync<VeterinarianDto>(JsonOptions);
        veterinarian.Should().NotBeNull();
        veterinarian!.Id.Should().Be(_claimableVeterinarian.Id.Value);

        var dbVeterinarian = await Context.Veterinarians
            .AsNoTracking()
            .SingleAsync(x => x.Id == _claimableVeterinarian.Id);
        dbVeterinarian.ExternalUserId.Should().Be("vet-claim");
    }

    [Fact]
    public async Task ShouldNotClaimVeterinarianLinkedToAnotherUser()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _otherLinkedVeterinarian.Email!,
            "vet-claim-2");
        using var client = CreateClient(factory);

        // Act
        var response = await client.PostAsync("veterinarians/me/claim", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldNotCreateSecondVeterinarianProfile()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _linkedVeterinarian.Email!,
            _linkedVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);
        var request = new CreateMyVeterinarianDto(
            "Dr. Second Profile",
            "+380501116666",
            "Kyiv",
            null);

        // Act
        var response = await client.PostAsJsonAsync(
            "veterinarians/me",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldReturnNotFoundWhenVeterinarianProfileMissing()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            "missing.vet@example.com",
            "vet-missing");
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync("veterinarians/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldForbidNonVeterinarianOnMyEndpoints()
    {
        // Arrange
        var client = Client;

        // Act
        var response = await client.GetAsync("veterinarians/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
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
