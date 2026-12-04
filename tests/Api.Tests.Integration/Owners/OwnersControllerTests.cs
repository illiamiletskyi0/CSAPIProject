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
        // Act
        var response = await Client.GetAsync(_ownerRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestOwner.Id.Value);
        responseDto.FullName.Should().Be(_secondTestOwner.FullName);
        responseDto.Phone.Should().Be(_secondTestOwner.Phone);
        responseDto.Email.Should().Be(_secondTestOwner.Email);
    }

    [Fact]
    public async Task ShouldNotGetOwnerByIdBecauseNotFound()
    {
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
    public async Task ShouldSearchOwners()
    {
        // Arrange
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}?search=john");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<OwnerDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Id.Should().Be(_firstTestOwner.Id.Value);
    }

    [Fact]
    public async Task ShouldGetOwnerPets()
    {
        // Arrange
        var pet = PetsTestData.FirstTestPet();
        await Context.Owners.AddAsync(_firstTestOwner);
        await Context.Pets.AddAsync(pet);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync($"{_ownersRoute}/{_firstTestOwner.Id.Value}/pets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Id.Should().Be(pet.Id.Value);
        responseDtos[0].Owner.Id.Should().Be(_firstTestOwner.Id.Value);
    }

    [Fact]
    public async Task ShouldNotGetOwnerPetsBecauseOwnerNotFound()
    {
        // Act
        var response = await Client.GetAsync($"{_ownersRoute}/{Guid.NewGuid()}/pets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
