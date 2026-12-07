using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.MedicalRecords;
using Domain.Owners;
using Domain.Pets;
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
        Context.MedicalRecords.RemoveRange(Context.MedicalRecords);
        await Context.SaveChangesAsync();

        Context.Pets.RemoveRange(Context.Pets);
        await Context.SaveChangesAsync();

        Context.Owners.RemoveRange(Context.Owners);
        await Context.SaveChangesAsync();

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
    public async Task ShouldNotDeleteVeterinarianWithMedicalRecords()
    {
        // Arrange
        var owner = Owner.New(
            OwnerId.New(),
            "Vet Delete Owner",
            "+380501113333",
            "vet.delete.owner@example.com",
            "Kyiv");
        var pet = Pet.New(
            PetId.New(),
            "PET-VET-DELETE-0001",
            owner.Id,
            "930000000000001",
            "Pet for vet delete test",
            "Vet Delete Pet",
            Species.Dog,
            2,
            PetAttributes.Empty());
        var medicalRecord = MedicalRecord.New(
            MedicalRecordId.New(),
            pet.Id,
            null,
            _firstVeterinarian.Id,
            MedicalRecordType.General,
            "Existing medical record",
            "This record blocks veterinarian deletion.",
            DateTime.UtcNow.AddMinutes(-5));

        await Context.Owners.AddAsync(owner);
        await Context.Pets.AddAsync(pet);
        await Context.MedicalRecords.AddAsync(medicalRecord);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var route = $"{_route}/{_firstVeterinarian.Id.Value}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var exists = await Context.Veterinarians
            .AsNoTracking()
            .AnyAsync(x => x.Id == _firstVeterinarian.Id);
        exists.Should().BeTrue();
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

    [Fact]
    public async Task ShouldSearchVeterinariansByFullName()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync($"{_route}?fullName=john");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].FullName.ToLower().Should().Contain("john");
    }

    [Fact]
    public async Task ShouldSearchVeterinariansByPhone()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync($"{_route}?phone=5011");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].Phone.Should().Contain("5011");
    }

    [Fact]
    public async Task ShouldSearchVeterinariansByEmail()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync($"{_route}?email=john.smith");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].Email.Should().NotBeNull();
        veterinarians[0].Email!.ToLower().Should().Contain("john.smith");
    }

    [Fact]
    public async Task ShouldSearchVeterinariansByAddress()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync($"{_route}?address=kyiv");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].Address.Should().NotBeNull();
        veterinarians[0].Address!.ToLower().Should().Contain("kyiv");
    }

    [Fact]
    public async Task ShouldSearchVeterinariansByMultipleFields()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(
            $"{_route}?fullName=john&phone=5011&email=john.smith");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].FullName.ToLower().Should().Contain("john");
        veterinarians[0].Phone.Should().Contain("5011");
        veterinarians[0].Email.Should().NotBeNull();
        veterinarians[0].Email!.ToLower().Should().Contain("john.smith");
    }

    [Fact]
    public async Task ShouldFilterVeterinariansByCreatedAtRange()
    {
        // Arrange
        var fromValue = DateTime.UtcNow.AddDays(-1);
        var toValue = DateTime.UtcNow.AddDays(1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));
        var to = Uri.EscapeDataString(toValue.ToString("O"));

        // Act
        var response = await Client.GetAsync(
            $"{_route}?createdAtFrom={from}&createdAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().HaveCount(3);
        veterinarians.Should().OnlyContain(x =>
            x.CreatedAt >= fromValue && x.CreatedAt <= toValue);
    }

    [Fact]
    public async Task ShouldFilterVeterinariansByCreatedAtFrom()
    {
        // Arrange
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(1).ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_route}?createdAtFrom={from}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterVeterinariansByCreatedAtTo()
    {
        // Arrange
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_route}?createdAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterVeterinariansByUpdatedAtRange()
    {
        // Arrange
        var veterinarian = await Context.Veterinarians
            .SingleAsync(x => x.Id == _secondVeterinarian.Id);
        veterinarian.UpdateDetails(
            "Dr. Jane Updated",
            "+380671119999",
            "jane.updated@example.com",
            "Lviv, Updated Street",
            "Updated");

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var fromValue = veterinarian.UpdatedAt!.Value.AddMinutes(-1);
        var toValue = veterinarian.UpdatedAt.Value.AddMinutes(1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));
        var to = Uri.EscapeDataString(toValue.ToString("O"));

        // Act
        var response = await Client.GetAsync(
            $"{_route}?updatedAtFrom={from}&updatedAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].Id.Should().Be(_secondVeterinarian.Id.Value);
        veterinarians[0].UpdatedAt.Should().NotBeNull();
        veterinarians.Should().OnlyContain(x =>
            x.UpdatedAt.HasValue &&
            x.UpdatedAt.Value >= fromValue &&
            x.UpdatedAt.Value <= toValue);
    }

    [Fact]
    public async Task ShouldFilterVeterinariansByUpdatedAtFrom()
    {
        // Arrange
        var veterinarian = await Context.Veterinarians
            .SingleAsync(x => x.Id == _secondVeterinarian.Id);
        veterinarian.UpdateDetails(
            "Dr. Jane Updated",
            "+380671119999",
            "jane.updated@example.com",
            "Lviv, Updated Street",
            "Updated");

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var fromValue = veterinarian.UpdatedAt!.Value.AddMinutes(-1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_route}?updatedAtFrom={from}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].Id.Should().Be(_secondVeterinarian.Id.Value);
        veterinarians[0].UpdatedAt.Should().NotBeNull();
        veterinarians.Should().OnlyContain(x =>
            x.UpdatedAt.HasValue &&
            x.UpdatedAt.Value >= fromValue);
    }

    [Fact]
    public async Task ShouldFilterVeterinariansByUpdatedAtTo()
    {
        // Arrange
        var veterinarian = await Context.Veterinarians
            .SingleAsync(x => x.Id == _secondVeterinarian.Id);
        veterinarian.UpdateDetails(
            "Dr. Jane Updated",
            "+380671119999",
            "jane.updated@example.com",
            "Lviv, Updated Street",
            "Updated");

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var toValue = veterinarian.UpdatedAt!.Value.AddMinutes(1);
        var to = Uri.EscapeDataString(toValue.ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_route}?updatedAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veterinarians = await response.Content
            .ReadFromJsonAsync<List<VeterinarianDto>>(JsonOptions);
        veterinarians.Should().NotBeNull();
        veterinarians!.Should().ContainSingle();
        veterinarians[0].Id.Should().Be(_secondVeterinarian.Id.Value);
        veterinarians[0].UpdatedAt.Should().NotBeNull();
        veterinarians.Should().OnlyContain(x =>
            x.UpdatedAt.HasValue &&
            x.UpdatedAt.Value <= toValue);
    }
}
