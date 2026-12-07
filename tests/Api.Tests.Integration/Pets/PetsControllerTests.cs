using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Dtos;
using Application.Common.Interfaces.Persistence;
using Domain.Owners;
using Domain.PetCategories;
using Domain.Pets;
using FluentAssertions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tests.Common;
using Tests.Data.Owners;
using Tests.Data.PetCategories;
using Tests.Data.Pets;
using Xunit;

namespace Api.Tests.Integration.Pets;

public class PetsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Owner _testOwner;
    private readonly Owner _secondTestOwner;
    private readonly PetCategory _firstCategory;
    private readonly PetCategory _secondCategory;
    private readonly IReadOnlyCollection<Guid> _categoryIds;
    private readonly Pet _firstTestPet;
    private readonly Pet _secondTestPet;
    private readonly Pet _thirdTestPet;

    private readonly string _petsRoute;
    private readonly string _petRoute;
    private readonly string _filterRoute;

    public PetsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _testOwner = OwnersTestData.FirstTestOwner();
        _secondTestOwner = OwnersTestData.SecondTestOwner();
        _firstCategory = PetCategoriesTestData.FirstTestCategory();
        _secondCategory = PetCategoriesTestData.SecondTestCategory();
        _categoryIds = [_firstCategory.Id.Value];
        _firstTestPet = PetsTestData.FirstTestPet();
        _secondTestPet = PetsTestData.SecondTestPet();
        _thirdTestPet = PetsTestData.ThirdTestPet();

        _petsRoute = "pets";
        _petRoute = $"{_petsRoute}/{_secondTestPet.Id}";
        _filterRoute = $"{_petsRoute}/filter";
    }

    public async Task InitializeAsync()
    {
        Factory.NotificationService.Clear();

        await Context.PetCategories.AddRangeAsync(_firstCategory, _secondCategory);
        await Context.Owners.AddAsync(_testOwner);
        await Context.Owners.AddAsync(_secondTestOwner);

        _secondTestPet.SyncCategories([_firstCategory]);
        await Context.Pets.AddAsync(_secondTestPet);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.Pets.RemoveRange(Context.Pets);

        await Context.SaveChangesAsync();

        Context.Owners.RemoveRange(Context.Owners);

        await Context.SaveChangesAsync();

        Context.PetCategories.RemoveRange(Context.PetCategories);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldCreatePet()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            _firstTestPet.MicrochipId,
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            _firstTestPet.AgeYears,
            _firstTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _firstTestPet.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        var responseDto = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Title.Should().StartWith("PET-");
        responseDto.Owner.Id.Should().Be(_testOwner.Id.Value);
        responseDto.Owner.FullName.Should().Be(_testOwner.FullName);
        responseDto.Categories.Should().ContainSingle(x => x.Id == _firstCategory.Id.Value);
        responseDto.MicrochipId.Should().Be(request.MicrochipId);
        responseDto.Description.Should().Be(request.Description);
        responseDto.Name.Should().Be(request.Name);
        responseDto.Species.Should().Be(request.Species);
        responseDto.AgeYears.Should().Be(request.AgeYears);
        responseDto.IsVaccinated.Should().Be(request.IsVaccinated);
        responseDto.Attributes.Should().Be(request.Attributes);
        responseDto.UpdatedAt.Should().BeNull();

        var dbPet = await Context.Pets
            .Include(x => x.CategoryLinks)
            .ThenInclude(x => x.PetCategory)
            .FirstOrDefaultAsync(x => x.Id == new PetId(responseDto.Id));

        dbPet.Should().NotBeNull();
        dbPet!.Title.Should().Be(responseDto.Title);
        dbPet.Categories.Should().ContainSingle(x => x.Id == _firstCategory.Id);
        dbPet.MicrochipId.Should().Be(request.MicrochipId);
        dbPet.Description.Should().Be(request.Description);
        dbPet.Name.Should().Be(request.Name);
        dbPet.Species.Should().Be(request.Species);
        dbPet.AgeYears.Should().Be(request.AgeYears);
        dbPet.IsVaccinated.Should().Be(request.IsVaccinated);
        dbPet.Attributes.Should().Be(request.Attributes);
        dbPet.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldSendNotificationAfterPetCreation()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            _firstTestPet.MicrochipId,
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            _firstTestPet.AgeYears,
            _firstTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _firstTestPet.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);
        var responseDto = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        responseDto.Should().NotBeNull();

        var notification = await Factory.NotificationService
            .WaitForNotificationAsync(TimeSpan.FromSeconds(5));

        notification.PetId.Should().Be(responseDto!.Id);
        notification.OwnerId.Should().Be(_testOwner.Id.Value);
        notification.OwnerEmail.Should().Be(_testOwner.Email);
        notification.PetTitle.Should().Be(responseDto.Title);
        notification.PetName.Should().Be(request.Name);
    }

    [Fact]
    public async Task ShouldGenerateUniquePetTitles()
    {
        // Arrange
        var firstRequest = new CreatePetDto(
            _testOwner.Id.Value,
            "333333333333333",
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            _firstTestPet.AgeYears,
            _firstTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _firstTestPet.Attributes);

        var secondRequest = firstRequest with
        {
            MicrochipId = "444444444444444"
        };

        // Act
        var firstResponse = await Client.PostAsJsonAsync(_petsRoute, firstRequest, JsonOptions);
        var secondResponse = await Client.PostAsJsonAsync(_petsRoute, secondRequest, JsonOptions);

        // Assert
        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var firstPet = await firstResponse.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        var secondPet = await secondResponse.Content.ReadFromJsonAsync<PetDto>(JsonOptions);

        firstPet.Should().NotBeNull();
        secondPet.Should().NotBeNull();
        firstPet!.Title.Should().StartWith("PET-");
        secondPet!.Title.Should().StartWith("PET-");
        firstPet.Title.Should().NotBe(secondPet.Title);
    }

    [Fact]
    public async Task ShouldCreatePetWithProvidedTitle()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            "333333333333333",
            "Friendly and playful dog",
            "Fluffy",
            Species.Dog,
            3,
            true,
            CategoryIds: _categoryIds,
            Attributes: new PetAttributes("Labrador", 12.5m, null),
            "PET-CUSTOM-0001");

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        var responseDto = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Title.Should().Be("PET-CUSTOM-0001");

        var dbPet = await Context.Pets.SingleAsync(x => x.Title == "PET-CUSTOM-0001");
        dbPet.MicrochipId.Should().Be(request.MicrochipId);
    }

    [Fact]
    public async Task ShouldNotCreatePetBecauseMicrochipIdAlreadyTaken()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            _secondTestPet.MicrochipId,
            _secondTestPet.Description,
            _secondTestPet.Name,
            _secondTestPet.Species,
            _secondTestPet.AgeYears,
            _secondTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _secondTestPet.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.IsSuccessStatusCode.Should().BeFalse();

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbPet =
            await Context.Pets.SingleAsync(x => x.MicrochipId == _secondTestPet.MicrochipId);
        dbPet.Id.Should().Be(_secondTestPet.Id);
    }

    [Fact]
    public async Task ShouldNotCreatePetBecauseTitleAlreadyTaken()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            "444444444444444",
            _secondTestPet.Description,
            _secondTestPet.Name,
            _secondTestPet.Species,
            _secondTestPet.AgeYears,
            _secondTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _secondTestPet.Attributes,
            _secondTestPet.Title);

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbPet = await Context.Pets.SingleAsync(x => x.MicrochipId == _secondTestPet.MicrochipId);
        dbPet.Id.Should().Be(_secondTestPet.Id);
    }

    [Fact]
    public async Task ShouldNotCreatePetBecauseTitleIsInvalid()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            "555555555555555",
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            _firstTestPet.AgeYears,
            _firstTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _firstTestPet.Attributes,
            "ab");

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.Pets.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldNotCreatePetBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            _firstTestPet.MicrochipId,
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            0,
            _firstTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _firstTestPet.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.Pets.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldUpdatePet()
    {
        // Arrange
        var request = new UpdatePetDto(
            _testOwner.Id.Value,
            _thirdTestPet.MicrochipId,
            _thirdTestPet.Description,
            _thirdTestPet.Name,
            _thirdTestPet.Species,
            _thirdTestPet.AgeYears,
            _thirdTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _thirdTestPet.Attributes,
            "PET-UPDATED-0001");

        // Act
        var response = await Client.PutAsJsonAsync(_petRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestPet.Id.Value);
        responseDto.Title.Should().Be("PET-UPDATED-0001");
        responseDto.Owner.Id.Should().Be(_testOwner.Id.Value);
        responseDto.Categories.Should().ContainSingle(x => x.Id == _firstCategory.Id.Value);
        responseDto.MicrochipId.Should().Be(request.MicrochipId);
        responseDto.Description.Should().Be(request.Description);
        responseDto.Name.Should().Be(request.Name);
        responseDto.Species.Should().Be(request.Species);
        responseDto.AgeYears.Should().Be(request.AgeYears);
        responseDto.IsVaccinated.Should().Be(request.IsVaccinated);
        responseDto.Attributes.Should().Be(request.Attributes);
        responseDto.UpdatedAt.Should().NotBeNull();
        responseDto.UpdatedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);

        var dbPet = await Context.Pets
            .Include(x => x.CategoryLinks)
            .ThenInclude(x => x.PetCategory)
            .FirstOrDefaultAsync(x => x.Id == _secondTestPet.Id);
        dbPet.Should().NotBeNull();
        dbPet!.Title.Should().Be("PET-UPDATED-0001");
        dbPet.Categories.Should().ContainSingle(x => x.Id == _firstCategory.Id);
        dbPet.MicrochipId.Should().Be(request.MicrochipId);
        dbPet.Description.Should().Be(request.Description);
        dbPet.Name.Should().Be(request.Name);
        dbPet.Species.Should().Be(request.Species);
        dbPet.AgeYears.Should().Be(request.AgeYears);
        dbPet.IsVaccinated.Should().Be(request.IsVaccinated);
        dbPet.Attributes.Should().Be(request.Attributes);
        dbPet.UpdatedAt.Should().NotBeNull();
        dbPet.UpdatedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task ShouldRollbackPetUpdateWhenCommitFails()
    {
        // Arrange
        var originalTitle = _secondTestPet.Title;
        var originalDescription = _secondTestPet.Description;

        using var factory = Factory
            .WithTestAuth()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<ITransactionManager>();
                    services.AddScoped<ITransactionManager>(provider =>
                        new FailingCommitTransactionManager(
                            new TransactionManager(
                                provider.GetRequiredService<ApplicationDbContext>())));
                });
            });
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TestAuthHandler.SchemeName);

        var request = new UpdatePetDto(
            _testOwner.Id.Value,
            _thirdTestPet.MicrochipId,
            _thirdTestPet.Description,
            _thirdTestPet.Name,
            _thirdTestPet.Species,
            _thirdTestPet.AgeYears,
            _thirdTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _thirdTestPet.Attributes,
            "PET-ROLLBACK-0001");

        // Act
        var response = await client.PutAsJsonAsync(_petRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        Context.ChangeTracker.Clear();
        var dbPet = await Context.Pets
            .AsNoTracking()
            .SingleAsync(x => x.Id == _secondTestPet.Id);
        dbPet.Title.Should().Be(originalTitle);
        dbPet.Description.Should().Be(originalDescription);
        dbPet.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldUpdatePetOwner()
    {
        // Arrange
        var request = new UpdatePetDto(
            _secondTestOwner.Id.Value,
            _thirdTestPet.MicrochipId,
            _thirdTestPet.Description,
            _thirdTestPet.Name,
            _thirdTestPet.Species,
            _thirdTestPet.AgeYears,
            _thirdTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _thirdTestPet.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync(_petRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Owner.Id.Should().Be(_secondTestOwner.Id.Value);
        responseDto.Owner.FullName.Should().Be(_secondTestOwner.FullName);

        var dbPet = await Context.Pets.SingleAsync(x => x.Id == _secondTestPet.Id);
        dbPet.OwnerId.Should().Be(_secondTestOwner.Id);
    }

    [Fact]
    public async Task ShouldUpdatePetCategories()
    {
        // Arrange
        var request = new UpdatePetDto(
            _testOwner.Id.Value,
            _thirdTestPet.MicrochipId,
            _thirdTestPet.Description,
            _thirdTestPet.Name,
            _thirdTestPet.Species,
            _thirdTestPet.AgeYears,
            _thirdTestPet.IsVaccinated,
            CategoryIds: [_secondCategory.Id.Value],
            Attributes: _thirdTestPet.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync(_petRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Categories.Should().ContainSingle(x => x.Id == _secondCategory.Id.Value);
        responseDto.Categories.Should().NotContain(x => x.Id == _firstCategory.Id.Value);

        var dbPet = await Context.Pets
            .Include(x => x.CategoryLinks)
            .ThenInclude(x => x.PetCategory)
            .SingleAsync(x => x.Id == _secondTestPet.Id);

        dbPet.Categories.Should().ContainSingle(x => x.Id == _secondCategory.Id);
        dbPet.Categories.Should().NotContain(x => x.Id == _firstCategory.Id);
    }

    [Fact]
    public async Task ShouldNotCreatePetBecauseCategoryNotFound()
    {
        // Arrange
        var missingCategoryId = Guid.NewGuid();
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            "666666666666666",
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            _firstTestPet.AgeYears,
            _firstTestPet.IsVaccinated,
            CategoryIds: [missingCategoryId],
            Attributes: _firstTestPet.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain(missingCategoryId.ToString());
        (await Context.Pets.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldNotCreatePetBecauseCategoryIdsAreEmpty()
    {
        // Arrange
        var request = new CreatePetDto(
            _testOwner.Id.Value,
            "777777777777777",
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            _firstTestPet.AgeYears,
            _firstTestPet.IsVaccinated,
            CategoryIds: [],
            Attributes: _firstTestPet.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_petsRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.Pets.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldNotUpdatePetBecauseCategoryNotFound()
    {
        // Arrange
        var missingCategoryId = Guid.NewGuid();
        var request = new UpdatePetDto(
            _testOwner.Id.Value,
            _thirdTestPet.MicrochipId,
            _thirdTestPet.Description,
            _thirdTestPet.Name,
            _thirdTestPet.Species,
            _thirdTestPet.AgeYears,
            _thirdTestPet.IsVaccinated,
            CategoryIds: [missingCategoryId],
            Attributes: _thirdTestPet.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync(_petRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain(missingCategoryId.ToString());
    }

    [Fact]
    public async Task ShouldNotUpdatePetBecauseMicrochipIdAlreadyTaken()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();

        var request = new UpdatePetDto(
            _testOwner.Id.Value,
            _firstTestPet.MicrochipId,
            _firstTestPet.Description,
            _firstTestPet.Name,
            _firstTestPet.Species,
            _firstTestPet.AgeYears,
            _firstTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _firstTestPet.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync(_petRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbPets = await Context.Pets.AsNoTracking().ToListAsync();
        dbPets.Should().HaveCount(2);

        var unchangedPet = dbPets.Single(x => x.Id == _firstTestPet.Id);
        unchangedPet.MicrochipId.Should().Be(_firstTestPet.MicrochipId);
        unchangedPet.Description.Should().Be(_firstTestPet.Description);
        unchangedPet.Name.Should().Be(_firstTestPet.Name);
        unchangedPet.Species.Should().Be(_firstTestPet.Species);
        unchangedPet.AgeYears.Should().Be(_firstTestPet.AgeYears);
        unchangedPet.IsVaccinated.Should().Be(_firstTestPet.IsVaccinated);
        unchangedPet.Attributes.Should().Be(_firstTestPet.Attributes);
        unchangedPet.UpdatedAt.Should().BeNull();

        var unchangedUpdatedPet = dbPets.Single(x => x.Id == _secondTestPet.Id);
        unchangedUpdatedPet.MicrochipId.Should().Be(_secondTestPet.MicrochipId);
        unchangedUpdatedPet.Description.Should().Be(_secondTestPet.Description);
        unchangedUpdatedPet.Name.Should().Be(_secondTestPet.Name);
        unchangedUpdatedPet.Species.Should().Be(_secondTestPet.Species);
        unchangedUpdatedPet.AgeYears.Should().Be(_secondTestPet.AgeYears);
        unchangedUpdatedPet.IsVaccinated.Should().Be(_secondTestPet.IsVaccinated);
        unchangedUpdatedPet.Attributes.Should().Be(_secondTestPet.Attributes);
        unchangedUpdatedPet.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotUpdatePetBecauseTitleAlreadyTaken()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();

        var request = new UpdatePetDto(
            _testOwner.Id.Value,
            _thirdTestPet.MicrochipId,
            _thirdTestPet.Description,
            _thirdTestPet.Name,
            _thirdTestPet.Species,
            _thirdTestPet.AgeYears,
            _thirdTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _thirdTestPet.Attributes,
            _firstTestPet.Title);

        // Act
        var response = await Client.PutAsJsonAsync(_petRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbPet = await Context.Pets.AsNoTracking().SingleAsync(x => x.Id == _secondTestPet.Id);
        dbPet.Title.Should().Be(_secondTestPet.Title);
        dbPet.MicrochipId.Should().Be(_secondTestPet.MicrochipId);
    }

    [Fact]
    public async Task ShouldNotUpdatePetBecausePetNotFound()
    {
        // Arrange
        var request = new UpdatePetDto(
            _testOwner.Id.Value,
            _thirdTestPet.MicrochipId,
            _thirdTestPet.Description,
            _thirdTestPet.Name,
            _thirdTestPet.Species,
            _thirdTestPet.AgeYears,
            _thirdTestPet.IsVaccinated,
            CategoryIds: _categoryIds,
            Attributes: _thirdTestPet.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync($"{_petsRoute}/{Guid.NewGuid()}", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dbPets = await Context.Pets.AsNoTracking().ToListAsync();
        dbPets.Should().ContainSingle();
        dbPets[0].Id.Should().Be(_secondTestPet.Id);
        dbPets[0].MicrochipId.Should().Be(_secondTestPet.MicrochipId);
        dbPets[0].Description.Should().Be(_secondTestPet.Description);
        dbPets[0].Name.Should().Be(_secondTestPet.Name);
        dbPets[0].Species.Should().Be(_secondTestPet.Species);
        dbPets[0].AgeYears.Should().Be(_secondTestPet.AgeYears);
        dbPets[0].IsVaccinated.Should().Be(_secondTestPet.IsVaccinated);
        dbPets[0].Attributes.Should().Be(_secondTestPet.Attributes);
        dbPets[0].UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldDeletePet()
    {
        // Arrange
        // Act
        var response = await Client.DeleteAsync(_petRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Context.Pets.AsNoTracking().AnyAsync(x => x.Id == _secondTestPet.Id)).Should().BeFalse();
        (await Context.Set<PetCategoryLink>().AsNoTracking()
                .AnyAsync(x => x.PetId == _secondTestPet.Id))
            .Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeletePetBecausePetNotFound()
    {
        // Arrange
        // Act
        var response = await Client.DeleteAsync($"{_petsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dbPet = await Context.Pets.AsNoTracking().SingleAsync();
        dbPet.Id.Should().Be(_secondTestPet.Id);
        dbPet.MicrochipId.Should().Be(_secondTestPet.MicrochipId);
        dbPet.Description.Should().Be(_secondTestPet.Description);
        dbPet.Name.Should().Be(_secondTestPet.Name);
        dbPet.Species.Should().Be(_secondTestPet.Species);
        dbPet.AgeYears.Should().Be(_secondTestPet.AgeYears);
        dbPet.IsVaccinated.Should().Be(_secondTestPet.IsVaccinated);
        dbPet.Attributes.Should().Be(_secondTestPet.Attributes);
        dbPet.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldGetAllPets()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync(_petsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().HaveCount(2);

        var firstDto = responseDtos.Single(x => x.Id == _firstTestPet.Id.Value);
        firstDto.MicrochipId.Should().Be(_firstTestPet.MicrochipId);
        firstDto.Description.Should().Be(_firstTestPet.Description);
        firstDto.Name.Should().Be(_firstTestPet.Name);
        firstDto.Species.Should().Be(_firstTestPet.Species);
        firstDto.AgeYears.Should().Be(_firstTestPet.AgeYears);
        firstDto.IsVaccinated.Should().Be(_firstTestPet.IsVaccinated);
        firstDto.Attributes.Should().Be(_firstTestPet.Attributes);
        firstDto.UpdatedAt.Should().BeNull();

        var secondDto = responseDtos.Single(x => x.Id == _secondTestPet.Id.Value);
        secondDto.Categories.Should().ContainSingle(x => x.Id == _firstCategory.Id.Value);
        secondDto.MicrochipId.Should().Be(_secondTestPet.MicrochipId);
        secondDto.Description.Should().Be(_secondTestPet.Description);
        secondDto.Name.Should().Be(_secondTestPet.Name);
        secondDto.Species.Should().Be(_secondTestPet.Species);
        secondDto.AgeYears.Should().Be(_secondTestPet.AgeYears);
        secondDto.IsVaccinated.Should().Be(_secondTestPet.IsVaccinated);
        secondDto.Attributes.Should().Be(_secondTestPet.Attributes);
        secondDto.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldGetAllPetsWhenThereAreNone()
    {
        // Arrange
        Context.Pets.RemoveRange(Context.Pets);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync(_petsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldGetPetById()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync(_petRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<PetDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestPet.Id.Value);
        responseDto.Categories.Should().ContainSingle(x => x.Id == _firstCategory.Id.Value);
        responseDto.MicrochipId.Should().Be(_secondTestPet.MicrochipId);
        responseDto.Description.Should().Be(_secondTestPet.Description);
        responseDto.Name.Should().Be(_secondTestPet.Name);
        responseDto.Species.Should().Be(_secondTestPet.Species);
        responseDto.AgeYears.Should().Be(_secondTestPet.AgeYears);
        responseDto.IsVaccinated.Should().Be(_secondTestPet.IsVaccinated);
        responseDto.Attributes.Should().Be(_secondTestPet.Attributes);
        responseDto.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotGetPetByIdBecausePetNotFound()
    {
        // Arrange
        var route = $"{_petsRoute}/{Guid.NewGuid()}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldFilterPetsByMicrochipId()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetDto(MicrochipId: "9876");

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x =>
            x.MicrochipId.Contains("9876", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ShouldFilterPetsByName()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetDto(Name: "fluf");

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x =>
            x.Name.Contains("fluf", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ShouldFilterPetsBySpecies()
    {
        // Arrange
        await Context.Pets.AddRangeAsync(_firstTestPet, _thirdTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetDto(Species: Species.Dog);

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().HaveCount(2);
        filteredDtos.Should().OnlyContain(x => x.Species == Species.Dog);
    }

    [Fact]
    public async Task ShouldFilterPetsByAgeYearsFrom()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetDto(AgeYearsFrom: 3);

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x => x.AgeYears >= 3);
    }

    [Fact]
    public async Task ShouldFilterPetsByAgeYearsTo()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetDto(AgeYearsTo: 2);

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x => x.AgeYears <= 2);
    }

    [Fact]
    public async Task ShouldFilterPetsByAgeYearsRange()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetDto(AgeYearsFrom: 2, AgeYearsTo: 3);

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().HaveCount(2);
        filteredDtos.Should().OnlyContain(x => x.AgeYears >= 2 && x.AgeYears <= 3);
    }

    [Fact]
    public async Task ShouldFilterPetsByIsVaccinated()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetDto(IsVaccinated: false);

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x => !x.IsVaccinated);
    }

    [Fact]
    public async Task ShouldFilterPetsByCreatedAtFrom()
    {
        // Arrange
        var request = new SearchPetDto(CreatedAtFrom: DateTime.UtcNow.AddDays(1));

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterPetsByCreatedAtTo()
    {
        // Arrange
        var request = new SearchPetDto(CreatedAtTo: DateTime.UtcNow.AddDays(-1));

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterPetsByCreatedAtRange()
    {
        // Arrange
        await Context.Pets.AddAsync(_firstTestPet);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var from = DateTime.UtcNow.AddDays(-1);
        var to = DateTime.UtcNow.AddDays(1);
        var request = new SearchPetDto(CreatedAtFrom: from, CreatedAtTo: to);

        // Act
        var response = await Client.PostAsJsonAsync(_filterRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().HaveCount(2);
        filteredDtos.Should().OnlyContain(x => x.CreatedAt >= from && x.CreatedAt <= to);
    }

    private sealed class FailingCommitTransactionManager(
        ITransactionManager inner) : ITransactionManager
    {
        public async Task<ITransactionScope> BeginTransactionAsync(
            CancellationToken cancellationToken)
        {
            var scope = await inner.BeginTransactionAsync(cancellationToken);
            return new FailingCommitTransactionScope(scope);
        }
    }

    private sealed class FailingCommitTransactionScope(
        ITransactionScope inner) : ITransactionScope
    {
        public Task CommitAsync(CancellationToken cancellationToken)
            => throw new InvalidOperationException(
                "Commit failed for the rollback test.");

        public Task RollbackAsync(CancellationToken cancellationToken)
            => inner.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
