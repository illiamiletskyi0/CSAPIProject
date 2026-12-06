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
        _firstOwner = Owner.New(
            OwnerId.New(),
            "John Client",
            "+380501112233",
            "john.client@example.com",
            "Kyiv",
            null,
            externalUserId: "client-1");

        _secondOwner = Owner.New(
            OwnerId.New(),
            "Jane Other",
            "+380671112233",
            "jane.other@example.com",
            "Lviv",
            null,
            externalUserId: "client-2");

        _claimableOwner = Owner.New(
            OwnerId.New(),
            "Claimable Owner",
            "+380931112233",
            "claim@example.com",
            "Odesa");

        _linkedOwner = Owner.New(
            OwnerId.New(),
            "Linked Owner",
            "+380441112233",
            "linked@example.com",
            "Dnipro",
            null,
            externalUserId: "other-client");

        _category = PetCategory.New(
            PetCategoryId.New(),
            "Client test category");

        _firstPet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0001",
            _firstOwner.Id,
            "900000000000001",
            "First client pet",
            "Fluffy",
            Species.Dog,
            3,
            true,
            new PetAttributes("Labrador", 12.5m, null));

        _secondPet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0002",
            _secondOwner.Id,
            "900000000000002",
            "Second client pet",
            "Whiskers",
            Species.Cat,
            2,
            false,
            new PetAttributes("British Shorthair", 4.2m, null));

        _updatePet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0003",
            _firstOwner.Id,
            "900000000000007",
            "Pet for update test",
            "Update Pet",
            Species.Dog,
            2,
            true,
            PetAttributes.Empty());

        _deletePet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0004",
            _firstOwner.Id,
            "900000000000008",
            "Pet for delete test",
            "Delete Pet",
            Species.Dog,
            2,
            true,
            PetAttributes.Empty());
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
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var response = await client.GetAsync("pets");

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
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var response = await client.GetAsync($"pets/{_secondPet.Id.Value}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldCreatePetForCurrentOwner()
    {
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
            true,
            CategoryIds: [_category.Id.Value],
            Attributes: PetAttributes.Empty());

        var response = await client.PostAsJsonAsync("pets", request, JsonOptions);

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
            true,
            CategoryIds: [_category.Id.Value],
            Attributes: new PetAttributes("Updated breed", 10m, null),
            Title: "PET-CLIENT-UPDATED");

        var response = await client.PutAsJsonAsync(
            $"pets/{_updatePet.Id.Value}",
            request,
            JsonOptions);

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
            false,
            CategoryIds: [_category.Id.Value],
            Attributes: PetAttributes.Empty(),
            Title: "PET-CLIENT-OTHER");

        var response = await client.PutAsJsonAsync(
            $"pets/{_secondPet.Id.Value}",
            request,
            JsonOptions);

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
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var response = await client.DeleteAsync($"pets/{_deletePet.Id.Value}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var exists = await Context.Pets
            .AsNoTracking()
            .AnyAsync(x => x.Id == _deletePet.Id);
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteOtherOwnerPet()
    {
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var response = await client.DeleteAsync($"pets/{_secondPet.Id.Value}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var exists = await Context.Pets
            .AsNoTracking()
            .AnyAsync(x => x.Id == _secondPet.Id);
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldReturnConflictWhenClientHasNoOwner()
    {
        using var factory = Factory.WithTestAuth(
            "",
            "no.owner@example.com",
            "client-no-owner");
        using var client = CreateClient(factory);

        var listResponse = await client.GetAsync("pets");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var pets = await listResponse.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        pets.Should().NotBeNull();
        pets!.Should().BeEmpty();

        var request = new CreatePetDto(
            _firstOwner.Id.Value,
            "900000000000004",
            "Pet without an owner profile",
            "No Owner Pet",
            Species.Cat,
            1,
            false,
            CategoryIds: [_category.Id.Value]);

        var createResponse = await client.PostAsJsonAsync("pets", request, JsonOptions);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldCreateOwnerProfile()
    {
        const string email = "new.client@example.com";
        const string userId = "client-new";

        using var factory = Factory.WithTestAuth("", email, userId);
        using var client = CreateClient(factory);

        var request = new CreateMyOwnerDto(
            "New Client",
            "+380501119999",
            "Kyiv",
            "Created from the client account");

        var response = await client.PostAsJsonAsync("owners/me", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var owner = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        owner.Should().NotBeNull();
        owner!.Email.Should().Be(email);

        var dbOwner = await Context.Owners
            .AsNoTracking()
            .SingleAsync(x => x.Id == new OwnerId(owner.Id));
        dbOwner.ExternalUserId.Should().Be(userId);

        var meResponse = await client.GetAsync("owners/me");
        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ShouldUpdateOwnOwnerProfile()
    {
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

        var response = await client.PutAsJsonAsync("owners/me", request, JsonOptions);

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
        const string email = "no.role@example.com";
        const string userId = "client-no-role";

        using var factory = Factory.WithTestAuth("", email, userId);
        using var client = CreateClient(factory);

        var request = new CreateMyOwnerDto(
            "No Role Client",
            "+380501118888",
            "Kyiv",
            null);

        var response = await client.PostAsJsonAsync("owners/me", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var owner = await response.Content.ReadFromJsonAsync<OwnerDto>(JsonOptions);
        owner.Should().NotBeNull();
        owner!.Email.Should().Be(email);
    }

    [Fact]
    public async Task ShouldClaimExistingOwnerByEmail()
    {
        using var factory = Factory.WithTestAuth(
            "",
            _claimableOwner.Email!,
            "client-claim");
        using var client = CreateClient(factory);

        var response = await client.PostAsync("owners/me/claim", null);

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
        using var factory = Factory.WithTestAuth(
            "",
            _linkedOwner.Email!,
            "client-claim-2");
        using var client = CreateClient(factory);

        var response = await client.PostAsync("owners/me/claim", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldReturnForbiddenForClientOnOwnerDetails()
    {
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var response = await client.GetAsync($"owners/{_secondOwner.Id.Value}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldUploadImageToOwnPet()
    {
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);
        using var content = CreateImageContent();

        var response = await client.PostAsync(
            $"pets/{_firstPet.Id.Value}/images",
            content);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var attachment = await response.Content
            .ReadFromJsonAsync<AttachmentDto>(JsonOptions);
        attachment.Should().NotBeNull();
        attachment!.PetId.Should().Be(_firstPet.Id.Value);
    }

    [Fact]
    public async Task ShouldNotUploadImageToOtherOwnerPet()
    {
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);
        using var content = CreateImageContent();

        var response = await client.PostAsync(
            $"pets/{_secondPet.Id.Value}/images",
            content);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotGetOtherOwnerPetImages()
    {
        using var factory = Factory.WithTestAuth(
            "",
            _firstOwner.Email!,
            _firstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var response = await client.GetAsync(
            $"pets/{_secondPet.Id.Value}/images");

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
