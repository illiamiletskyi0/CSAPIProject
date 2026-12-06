using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Veterinarians;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Veterinarians;
using Xunit;

namespace Api.Tests.Integration.Veterinarians;

public class VeterinariansControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Veterinarian _firstVeterinarian;
    private readonly Veterinarian _secondVeterinarian;
    private readonly Veterinarian _thirdVeterinarian;
    private readonly string _route;

    public VeterinariansControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstVeterinarian = VeterinariansTestData.FirstTestVeterinarian();
        _secondVeterinarian = VeterinariansTestData.SecondTestVeterinarian();
        _thirdVeterinarian = VeterinariansTestData.ThirdTestVeterinarian();
        _route = "veterinarians";
    }

    public async Task InitializeAsync()
    {
        await Context.Veterinarians.AddRangeAsync(
            _firstVeterinarian,
            _secondVeterinarian,
            _thirdVeterinarian);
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
    public async Task ShouldCreateVeterinarian()
    {
        // Arrange
        var request = new CreateVeterinarianDto(
            "Dr. New Vet",
            "+380501119999",
            "new.vet@example.com",
            "Kyiv",
            "New veterinarian");

        // Act
        var response = await Client.PostAsJsonAsync(_route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var veterinarian = await response.Content
            .ReadFromJsonAsync<VeterinarianDto>(JsonOptions);
        veterinarian.Should().NotBeNull();
        veterinarian!.FullName.Should().Be(request.FullName);
        veterinarian.Email.Should().Be(request.Email);

        var dbVeterinarian = await Context.Veterinarians
            .AsNoTracking()
            .SingleAsync(x => x.Id == new VeterinarianId(veterinarian.Id));
        dbVeterinarian.Phone.Should().Be(request.Phone);
    }

    [Fact]
    public async Task ShouldNotCreateVeterinarianWithDuplicateEmail()
    {
        // Arrange
        var request = new CreateVeterinarianDto(
            "Dr. Duplicate Vet",
            "+380501118888",
            _firstVeterinarian.Email!,
            "Kyiv",
            null);

        // Act
        var response = await Client.PostAsJsonAsync(_route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldNotCreateVeterinarianWithInvalidRequest()
    {
        // Arrange
        var request = new CreateVeterinarianDto(
            "A",
            "1",
            "not-an-email",
            null,
            null);

        // Act
        var response = await Client.PostAsJsonAsync(_route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldGetVeterinarianById()
    {
        // Arrange
        var route = $"{_route}/{_firstVeterinarian.Id.Value}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarian = await response.Content
            .ReadFromJsonAsync<VeterinarianDto>(JsonOptions);
        veterinarian.Should().NotBeNull();
        veterinarian!.Id.Should().Be(_firstVeterinarian.Id.Value);
        veterinarian.FullName.Should().Be(_firstVeterinarian.FullName);
    }

    [Fact]
    public async Task ShouldNotGetVeterinarianByIdBecauseNotFound()
    {
        // Arrange
        var route = $"{_route}/{Guid.NewGuid()}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldGetAllVeterinarians()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(_route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().Contain(x => x.Id == _firstVeterinarian.Id.Value);
        veterinarians.Should().Contain(x => x.Id == _secondVeterinarian.Id.Value);
    }

    [Fact]
    public async Task ShouldUpdateVeterinarian()
    {
        // Arrange
        var route = $"{_route}/{_secondVeterinarian.Id.Value}";
        var request = new UpdateVeterinarianDto(
            "Dr. Jane Updated",
            "+380671119999",
            _secondVeterinarian.Email,
            "Lviv, Updated Street",
            "Updated");

        // Act
        var response = await Client.PutAsJsonAsync(route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarian = await response.Content
            .ReadFromJsonAsync<VeterinarianDto>(JsonOptions);
        veterinarian.Should().NotBeNull();
        veterinarian!.FullName.Should().Be(request.FullName);

        var dbVeterinarian = await Context.Veterinarians
            .AsNoTracking()
            .SingleAsync(x => x.Id == _secondVeterinarian.Id);
        dbVeterinarian.Phone.Should().Be(request.Phone);
        dbVeterinarian.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldDeleteVeterinarian()
    {
        // Arrange
        var route = $"{_route}/{_thirdVeterinarian.Id.Value}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var exists = await Context.Veterinarians
            .AsNoTracking()
            .AnyAsync(x => x.Id == _thirdVeterinarian.Id);
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteVeterinarianBecauseNotFound()
    {
        // Arrange
        var route = $"{_route}/{Guid.NewGuid()}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
