using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Owners;
using Domain.PetCategories;
using Domain.Pets;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Owners;
using Xunit;

namespace Api.Tests.Integration.Owners;

public class OwnerAccessTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Owner _firstOwner;
    private readonly Owner _secondOwner;
    private readonly Owner _claimableOwner;
    private readonly Owner _linkedOwner;
    private readonly Pet _firstPet;
    private readonly Pet _secondPet;
    private readonly Pet _updatePet;
    private readonly Pet _deletePet;
    private readonly PetCategory _category;

    public OwnerAccessTests(IntegrationTestWebFactory factory) : base(factory)
    {
        var data = OwnerAccessTestData.Create();

        _firstOwner = data.FirstOwner;
        _secondOwner = data.SecondOwner;
        _claimableOwner = data.ClaimableOwner;
        _linkedOwner = data.LinkedOwner;
        _category = data.Category;
        _firstPet = data.FirstPet;
        _secondPet = data.SecondPet;
        _updatePet = data.UpdatePet;
        _deletePet = data.DeletePet;
    }

    public async Task InitializeAsync()
    {
        await Context.PetCategories.AddAsync(_category);
        await Context.Owners.AddRangeAsync(
            _firstOwner,
            _secondOwner,
            _claimableOwner,
            _linkedOwner);
        await Context.Pets.AddRangeAsync(
            _firstPet,
            _secondPet,
            _updatePet,
            _deletePet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.ChangeTracker.Clear();
        Context.Pets.RemoveRange(Context.Pets);
        await Context.SaveChangesAsync();

        Context.Owners.RemoveRange(Context.Owners);
        await Context.SaveChangesAsync();

        Context.PetCategories.RemoveRange(Context.PetCategories);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldReturnOnlyOwnPets()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync("pets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pets = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        pets.Should().NotBeNull();
        pets!.Should().Contain(x => x.Id == _firstPet.Id.Value);
        pets.Should().NotContain(x => x.Id == _secondPet.Id.Value);
        pets.Should().OnlyContain(x => x.Owner.Id == _firstOwner.Id.Value);
    }

    [Fact]
    public async Task ShouldReturnOnlyOwnPetsWhenFiltering()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new SearchPetDto();

        // Act
        var response = await client.PostAsJsonAsync("pets/filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pets = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        pets.Should().NotBeNull();
        pets!.Should().Contain(x => x.Id == _firstPet.Id.Value);
        pets.Should().NotContain(x => x.Id == _secondPet.Id.Value);
        pets.Should().OnlyContain(x => x.Owner.Id == _firstOwner.Id.Value);
    }

    [Fact]
    public async Task ShouldNotGetOtherOwnerPet()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync($"pets/{_secondPet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldCreatePetForCurrentOwner()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new CreatePetDto(
            _secondOwner.Id.Value,
            "900000000000003",
            "Pet created by a client",
            "Client Pet",
            Species.Dog,
            1,
            CategoryIds: [_category.Id.Value],
            Title: "PET-CLIENT-CREATED",
            Attributes: PetAttributes.Empty());

        // Act
        var response = await client.PostAsJsonAsync("pets", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var pet = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        pet.Should().NotBeNull();
        pet!.Owner.Id.Should().Be(_firstOwner.Id.Value);

        var dbPet = await Context.Pets
            .AsNoTracking()
            .SingleAsync(x => x.Id == new PetId(pet.Id));
        dbPet.OwnerId.Should().Be(_firstOwner.Id);
    }

    [Fact]
    public async Task ShouldUpdateOwnPetAsClient()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new UpdatePetDto(
            _secondOwner.Id.Value,
            "900000000000005",
            "Updated by the client",
            "Updated Pet",
            Species.Dog,
            4,
            CategoryIds: [_category.Id.Value],
            Attributes: new PetAttributes("Updated breed", 10m, null),
            Title: "PET-CLIENT-UPDATED");

        // Act
        var response = await client.PutAsJsonAsync(
            $"pets/{_updatePet.Id.Value}",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pet = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        pet.Should().NotBeNull();
        pet!.Owner.Id.Should().Be(_firstOwner.Id.Value);

        var dbPet = await Context.Pets
            .AsNoTracking()
            .SingleAsync(x => x.Id == _updatePet.Id);
        dbPet.OwnerId.Should().Be(_firstOwner.Id);
        dbPet.MicrochipId.Should().Be(request.MicrochipId);
    }

    [Fact]
    public async Task ShouldNotUpdateOtherOwnerPet()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new UpdatePetDto(
            _firstOwner.Id.Value,
            "900000000000006",
            "Attempted update of another pet",
            "Other Pet",
            Species.Cat,
            3,
            CategoryIds: [_category.Id.Value],
            Attributes: PetAttributes.Empty(),
            Title: "PET-CLIENT-OTHER");

        // Act
        var response = await client.PutAsJsonAsync(
            $"pets/{_secondPet.Id.Value}",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dbPet = await Context.Pets
            .AsNoTracking()
            .SingleAsync(x => x.Id == _secondPet.Id);
        dbPet.OwnerId.Should().Be(_secondOwner.Id);
        dbPet.MicrochipId.Should().Be(_secondPet.MicrochipId);
    }

    [Fact]
    public async Task ShouldDeleteOwnPetAsClient()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.DeleteAsync($"pets/{_deletePet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var exists = await Context.Pets
            .AsNoTracking()
            .AnyAsync(x => x.Id == _deletePet.Id);
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteOtherOwnerPet()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.DeleteAsync($"pets/{_secondPet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var exists = await Context.Pets
            .AsNoTracking()
            .AnyAsync(x => x.Id == _secondPet.Id);
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldReturnConflictWhenClientHasNoOwner()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            "no.owner@example.com",
            "client-no-owner");
        using var client = CreateClient(factory);

        var request = new CreatePetDto(
            _firstOwner.Id.Value,
            "900000000000004",
            "Pet without an owner profile",
            "No Owner Pet",
            Species.Cat,
            1,
            CategoryIds: [_category.Id.Value],
            Title: "PET-NO-OWNER");

        // Act
        var listResponse = await client.GetAsync("pets");
        var pets = await listResponse.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        var createResponse = await client.PostAsJsonAsync("pets", request, JsonOptions);

        // Assert
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        pets.Should().NotBeNull();
        pets!.Should().BeEmpty();
        createResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldCreateOwnerProfile()
    {
        // Arrange
        const string email = "new.client@example.com";
        const string userId = "client-new";

        using var factory = Factory.WithTestAuth("", email, userId);
        using var client = CreateClient(factory);

        var request = new CreateMyOwnerDto(
            "New Client",
            "+380501119999",
            "Kyiv",
            "Created from the client account");

        // Act
        var response = await client.PostAsJsonAsync("owners/me", request, JsonOptions);
        var meResponse = await client.GetAsync("owners/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var owner = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        owner.Should().NotBeNull();
        owner!.Email.Should().Be(email);

        var dbOwner = await Context.Owners
            .AsNoTracking()
            .SingleAsync(x => x.Id == new OwnerId(owner.Id));
        dbOwner.ExternalUserId.Should().Be(userId);
        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ShouldUpdateOwnOwnerProfile()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new UpdateMyOwnerDto(
            "John Client Updated",
            "+380501112244",
            "Kyiv, Updated Street 2",
            "Updated by the client");

        // Act
        var response = await client.PutAsJsonAsync("owners/me", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var owner = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        owner.Should().NotBeNull();
        owner!.FullName.Should().Be("John Client Updated");
        owner.Email.Should().Be(_firstOwner.Email);

        var dbOwner = await Context.Owners
            .AsNoTracking()
            .SingleAsync(x => x.Id == _firstOwner.Id);
        dbOwner.Email.Should().Be(_firstOwner.Email);
        dbOwner.ExternalUserId.Should().Be(_firstOwner.ExternalUserId);
    }

    [Fact]
    public async Task ShouldAllowClientEndpointsWithoutRole()
    {
        // Arrange
        const string email = "no.role@example.com";
        const string userId = "client-no-role";

        using var factory = Factory.WithTestAuth("", email, userId);
        using var client = CreateClient(factory);

        var request = new CreateMyOwnerDto(
            "No Role Client",
            "+380501118888",
            "Kyiv",
            null);

        // Act
        var response = await client.PostAsJsonAsync("owners/me", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var owner = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        owner.Should().NotBeNull();
        owner!.Email.Should().Be(email);
    }

    [Fact]
    public async Task ShouldClaimExistingOwnerByEmail()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _claimableOwner.Email!,
            "client-claim");
        using var client = CreateClient(factory);

        // Act
        var response = await client.PostAsync("owners/me/claim", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var owner = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        owner.Should().NotBeNull();
        owner!.Id.Should().Be(_claimableOwner.Id.Value);

        var dbOwner = await Context.Owners
            .AsNoTracking()
            .SingleAsync(x => x.Id == _claimableOwner.Id);
        dbOwner.ExternalUserId.Should().Be("client-claim");
    }

    [Fact]
    public async Task ShouldNotClaimOwnerLinkedToAnotherUser()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _linkedOwner.Email!,
            "client-claim-2");
        using var client = CreateClient(factory);

        // Act
        var response = await client.PostAsync("owners/me/claim", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldReturnForbiddenForClientOnOwnerDetails()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync($"owners/{_secondOwner.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldUploadImageToOwnPet()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);
        using var content = CreateImageContent();

        // Act
        var response = await client.PostAsync(
            $"pets/{_firstPet.Id.Value}/images",
            content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var attachment = await response.Content
            .ReadFromJsonAsync<AttachmentDto>(JsonOptions);
        attachment.Should().NotBeNull();
        attachment!.PetId.Should().Be(_firstPet.Id.Value);
    }

    [Fact]
    public async Task ShouldNotUploadImageToOtherOwnerPet()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);
        using var content = CreateImageContent();

        // Act
        var response = await client.PostAsync(
            $"pets/{_secondPet.Id.Value}/images",
            content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotGetOtherOwnerPetImages()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"pets/{_secondPet.Id.Value}/images");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static MultipartFormDataContent CreateImageContent()
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent([1, 2, 3]);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "client.png");
        return content;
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
