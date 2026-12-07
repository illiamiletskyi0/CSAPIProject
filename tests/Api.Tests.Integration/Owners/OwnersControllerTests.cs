using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Owners;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Owners;
using Tests.Data.Pets;
using Xunit;

namespace Api.Tests.Integration.Owners;

public class OwnersControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Owner _firstTestOwner;
    private readonly Owner _secondTestOwner;

    private readonly string _ownersRoute;
    private readonly string _ownerRoute;

    public OwnersControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstTestOwner = OwnersTestData.FirstTestOwner();
        _secondTestOwner = OwnersTestData.SecondTestOwner();

        _ownersRoute = "owners";
        _ownerRoute = $"{_ownersRoute}/{_secondTestOwner.Id.Value}";
    }

    public async Task InitializeAsync()
    {
        await Context.Owners.AddAsync(_secondTestOwner);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.Pets.RemoveRange(Context.Pets);

        await Context.SaveChangesAsync();

        Context.Owners.RemoveRange(Context.Owners);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldCreateOwner()
    {
        // Arrange
        var request = new CreateOwnerDto(
            "Alice Brown",
            "+380931112233",
            "alice.brown@example.com",
            "Odesa, Sea Street 3");

        // Act
        var response = await Client.PostAsJsonAsync(_ownersRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.FullName.Should().Be(request.FullName);
        responseDto.Phone.Should().Be(request.Phone);
        responseDto.Email.Should().Be(request.Email);

        var dbOwner = await Context.Owners.SingleAsync(x => x.Id == new OwnerId(responseDto.Id));
        dbOwner.FullName.Should().Be(request.FullName);
        dbOwner.Phone.Should().Be(request.Phone);
        dbOwner.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotCreateOwnerBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreateOwnerDto("A", "123");

        // Act
        var response = await Client.PostAsJsonAsync(_ownersRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.Owners.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldGetOwnerById()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync(_ownerRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<OwnerDetailsDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestOwner.Id.Value);
        responseDto.FullName.Should().Be(_secondTestOwner.FullName);
        responseDto.Phone.Should().Be(_secondTestOwner.Phone);
        responseDto.Email.Should().Be(_secondTestOwner.Email);
        responseDto.Pets.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldGetOwnerByIdWithPets()
    {
        // Arrange
        var pet = PetsTestData.FirstTestPet();
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.Pets.AddAsync(pet);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}/{_firstTestOwner.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<OwnerDetailsDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_firstTestOwner.Id.Value);
        responseDto.Pets.Should().ContainSingle(x => x.Id == pet.Id.Value);
    }

    [Fact]
    public async Task ShouldNotGetOwnerByIdBecauseNotFound()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"{_ownersRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldUpdateOwner()
    {
        // Arrange
        var request = new UpdateOwnerDto(
            "Jane Updated",
            "+380671119999",
            "jane.updated@example.com",
            "Lviv, Blue Street 5",
            "Updated notes");

        // Act
        var response = await Client.PutAsJsonAsync(_ownerRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.FullName.Should().Be(request.FullName);
        responseDto.Phone.Should().Be(request.Phone);
        responseDto.Email.Should().Be(request.Email);
        responseDto.UpdatedAt.Should().NotBeNull();
        responseDto.UpdatedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);

        var dbOwner = await Context.Owners.SingleAsync(x => x.Id == _secondTestOwner.Id);
        dbOwner.FullName.Should().Be(request.FullName);
        dbOwner.Phone.Should().Be(request.Phone);
        dbOwner.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldNotUpdateOwnerBecauseNotFound()
    {
        // Arrange
        var request = new UpdateOwnerDto(
            "Nobody",
            "+380501110000");

        // Act
        var response = await Client.PutAsJsonAsync($"{_ownersRoute}/{Guid.NewGuid()}", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldDeleteOwner()
    {
        // Arrange
        // Act
        var response = await Client.DeleteAsync(_ownerRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Context.Owners.AsNoTracking().AnyAsync(x => x.Id == _secondTestOwner.Id))
            .Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteOwnerBecauseNotFound()
    {
        // Arrange
        // Act
        var response = await Client.DeleteAsync($"{_ownersRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotDeleteOwnerBecauseHasPets()
    {
        // Arrange
        var pet = PetsTestData.FirstTestPet();
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.Pets.AddAsync(pet);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.DeleteAsync($"{_ownersRoute}/{_firstTestOwner.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Context.Owners.AsNoTracking().AnyAsync(x => x.Id == _firstTestOwner.Id))
            .Should().BeTrue();
        (await Context.Pets.AsNoTracking().AnyAsync(x => x.Id == pet.Id))
            .Should().BeTrue();
    }

    [Fact]
    public async Task ShouldGetAllOwners()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync(_ownersRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().HaveCount(2);
        responseDtos.Should().Contain(x => x.Id == _firstTestOwner.Id.Value);
        responseDtos.Should().Contain(x => x.Id == _secondTestOwner.Id.Value);
    }

    [Fact]
    public async Task ShouldSearchOwnersByFullName()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?fullName=john");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].FullName.ToLower().Should().Contain("john");
    }

    [Fact]
    public async Task ShouldSearchOwnersByPhone()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?phone=5011");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Phone.Should().Contain("5011");
    }

    [Fact]
    public async Task ShouldSearchOwnersByEmail()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?email=john.doe");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Email.Should().NotBeNull();
        responseDtos[0].Email!.ToLower().Should().Contain("john.doe");
    }

    [Fact]
    public async Task ShouldSearchOwnersByAddress()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?address=main");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Address.Should().NotBeNull();
        responseDtos[0].Address!.ToLower().Should().Contain("main");
    }

    [Fact]
    public async Task ShouldSearchOwnersByMultipleFields()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync(
            $"{_ownersRoute}?fullName=john&phone=5011&email=john.doe");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].FullName.ToLower().Should().Contain("john");
        responseDtos[0].Phone.Should().Contain("5011");
        responseDtos[0].Email.Should().NotBeNull();
        responseDtos[0].Email!.ToLower().Should().Contain("john.doe");
    }

    [Fact]
    public async Task ShouldFilterOwnersByCreatedAtRange()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var fromValue = DateTime.UtcNow.AddDays(-1);
        var toValue = DateTime.UtcNow.AddDays(1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));
        var to = Uri.EscapeDataString(toValue.ToString("O"));

        // Act
        var response = await Client.GetAsync(
            $"{_ownersRoute}?createdAtFrom={from}&createdAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().HaveCount(2);
        responseDtos.Should().OnlyContain(x =>
            x.CreatedAt >= fromValue && x.CreatedAt <= toValue);
    }

    [Fact]
    public async Task ShouldFilterOwnersByCreatedAtFrom()
    {
        // Arrange
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(1).ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?createdAtFrom={from}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterOwnersByCreatedAtTo()
    {
        // Arrange
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?createdAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterOwnersByUpdatedAtRange()
    {
        // Arrange
        var owner = await Context.Owners.SingleAsync(x => x.Id == _secondTestOwner.Id);
        owner.UpdateDetails(
            "Jane Updated",
            "+380671119999",
            "jane.updated@example.com",
            "Lviv, Blue Street 5",
            "Updated notes");

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var fromValue = DateTime.UtcNow.AddDays(-1);
        var toValue = DateTime.UtcNow.AddDays(1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));
        var to = Uri.EscapeDataString(toValue.ToString("O"));

        // Act
        var response = await Client.GetAsync(
            $"{_ownersRoute}?updatedAtFrom={from}&updatedAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].UpdatedAt.Should().NotBeNull();
        responseDtos.Should().OnlyContain(x =>
            x.UpdatedAt.HasValue &&
            x.UpdatedAt.Value >= fromValue &&
            x.UpdatedAt.Value <= toValue);
    }

    [Fact]
    public async Task ShouldFilterOwnersByUpdatedAtFrom()
    {
        // Arrange
        var owner = await Context.Owners.SingleAsync(x => x.Id == _secondTestOwner.Id);
        owner.UpdateDetails(
            "Jane Updated",
            "+380671119999",
            "jane.updated@example.com",
            "Lviv, Blue Street 5",
            "Updated notes");

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var fromValue = owner.UpdatedAt!.Value.AddMinutes(-1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?updatedAtFrom={from}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Id.Should().Be(_secondTestOwner.Id.Value);
        responseDtos[0].UpdatedAt.Should().NotBeNull();
        responseDtos.Should().OnlyContain(x =>
            x.UpdatedAt.HasValue &&
            x.UpdatedAt.Value >= fromValue);
    }

    [Fact]
    public async Task ShouldFilterOwnersByUpdatedAtTo()
    {
        // Arrange
        var owner = await Context.Owners.SingleAsync(x => x.Id == _secondTestOwner.Id);
        owner.UpdateDetails(
            "Jane Updated",
            "+380671119999",
            "jane.updated@example.com",
            "Lviv, Blue Street 5",
            "Updated notes");

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var toValue = owner.UpdatedAt!.Value.AddMinutes(1);
        var to = Uri.EscapeDataString(toValue.ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?updatedAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Id.Should().Be(_secondTestOwner.Id.Value);
        responseDtos[0].UpdatedAt.Should().NotBeNull();
        responseDtos.Should().OnlyContain(x =>
            x.UpdatedAt.HasValue &&
            x.UpdatedAt.Value <= toValue);
    }
}
