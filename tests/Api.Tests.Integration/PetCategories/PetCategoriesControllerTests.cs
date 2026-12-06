using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.PetCategories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Owners;
using Tests.Data.PetCategories;
using Tests.Data.Pets;
using Xunit;

namespace Api.Tests.Integration.PetCategories;

public class PetCategoriesControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly PetCategory _firstTestCategory;
    private readonly PetCategory _secondTestCategory;
    private readonly string _categoriesRoute;
    private readonly string _categoryRoute;

    public PetCategoriesControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstTestCategory = PetCategoriesTestData.FirstTestCategory();
        _secondTestCategory = PetCategoriesTestData.SecondTestCategory();
        _categoriesRoute = "pet-categories";
        _categoryRoute = $"{_categoriesRoute}/{_firstTestCategory.Id.Value}";
    }

    public async Task InitializeAsync()
    {
        await Context.PetCategories.AddAsync(_firstTestCategory);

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
    public async Task ShouldCreatePetCategory()
    {
        // Arrange
        var request = new CreatePetCategoryDto("Post-surgery");

        // Act
        var response = await Client.PostAsJsonAsync(_categoriesRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<PetCategoryDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Name.Should().Be(request.Name);

        var dbCategory = await Context.PetCategories
            .SingleAsync(x => x.Id == new PetCategoryId(responseDto.Id));
        dbCategory.Name.Should().Be(request.Name);
    }

    [Fact]
    public async Task ShouldNotCreatePetCategoryBecauseNameAlreadyTaken()
    {
        // Arrange
        var request = new CreatePetCategoryDto(_firstTestCategory.Name);

        // Act
        var response = await Client.PostAsJsonAsync(_categoriesRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Context.PetCategories.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldNotCreatePetCategoryBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreatePetCategoryDto(" ");

        // Act
        var response = await Client.PostAsJsonAsync(_categoriesRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.PetCategories.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldGetPetCategoryById()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync(_categoryRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content
            .ReadFromJsonAsync<PetCategoryDetailsDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_firstTestCategory.Id.Value);
        responseDto.Name.Should().Be(_firstTestCategory.Name);
        responseDto.Pets.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldGetPetCategoryByIdWithPets()
    {
        // Arrange
        var owner = OwnersTestData.FirstTestOwner();
        var pet = PetsTestData.FirstTestPet();
        var category = await Context.PetCategories
            .SingleAsync(x => x.Id == _firstTestCategory.Id);
        pet.SyncCategories([category]);

        await Context.Owners.AddAsync(owner);
        await Context.Pets.AddAsync(pet);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync(_categoryRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content
            .ReadFromJsonAsync<PetCategoryDetailsDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Pets.Should().ContainSingle(x => x.Id == pet.Id.Value);
    }

    [Fact]
    public async Task ShouldNotGetPetCategoryByIdBecauseNotFound()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"{_categoriesRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldGetAllPetCategories()
    {
        // Arrange
        await Context.PetCategories.AddAsync(_secondTestCategory);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync(_categoriesRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content
            .ReadFromJsonAsync<List<PetCategoryDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().HaveCount(2);
    }

    [Fact]
    public async Task ShouldUpdatePetCategory()
    {
        // Arrange
        var request = new UpdatePetCategoryDto("Updated category");

        // Act
        var response = await Client.PutAsJsonAsync(_categoryRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<PetCategoryDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Name.Should().Be(request.Name);

        var dbCategory = await Context.PetCategories
            .SingleAsync(x => x.Id == _firstTestCategory.Id);
        dbCategory.Name.Should().Be(request.Name);
    }

    [Fact]
    public async Task ShouldNotUpdatePetCategoryBecauseNameAlreadyTaken()
    {
        // Arrange
        await Context.PetCategories.AddAsync(_secondTestCategory);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new UpdatePetCategoryDto(_secondTestCategory.Name);

        // Act
        var response = await Client.PutAsJsonAsync(_categoryRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldNotUpdatePetCategoryBecauseNotFound()
    {
        // Arrange
        var request = new UpdatePetCategoryDto("Updated category");

        // Act
        var response = await Client.PutAsJsonAsync(
            $"{_categoriesRoute}/{Guid.NewGuid()}",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdatePetCategoryBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new UpdatePetCategoryDto(" ");

        // Act
        var response = await Client.PutAsJsonAsync(_categoryRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldDeletePetCategory()
    {
        // Arrange
        // Act
        var response = await Client.DeleteAsync(_categoryRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Context.PetCategories.AsNoTracking()
                .AnyAsync(x => x.Id == _firstTestCategory.Id))
            .Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeletePetCategoryBecauseInUse()
    {
        // Arrange
        var owner = OwnersTestData.FirstTestOwner();
        var pet = PetsTestData.FirstTestPet();
        var category = await Context.PetCategories
            .SingleAsync(x => x.Id == _firstTestCategory.Id);
        pet.SyncCategories([category]);

        await Context.Owners.AddAsync(owner);
        await Context.Pets.AddAsync(pet);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.DeleteAsync(_categoryRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Context.PetCategories.AsNoTracking()
                .AnyAsync(x => x.Id == _firstTestCategory.Id))
            .Should().BeTrue();
    }

    [Fact]
    public async Task ShouldNotDeletePetCategoryBecauseNotFound()
    {
        // Arrange
        // Act
        var response = await Client.DeleteAsync($"{_categoriesRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldSearchPetCategoriesByName()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"{_categoriesRoute}?name=vacc");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content
            .ReadFromJsonAsync<List<PetCategoryDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().ContainSingle();
        responseDtos[0].Name.ToLower().Should().Contain("vacc");
    }

    [Fact]
    public async Task ShouldFilterPetCategoriesByCreatedAtRange()
    {
        // Arrange
        await Context.PetCategories.AddAsync(_secondTestCategory);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var fromValue = DateTime.UtcNow.AddDays(-1);
        var toValue = DateTime.UtcNow.AddDays(1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));
        var to = Uri.EscapeDataString(toValue.ToString("O"));

        // Act
        var response = await Client.GetAsync(
            $"{_categoriesRoute}?createdAtFrom={from}&createdAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content
            .ReadFromJsonAsync<List<PetCategoryDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().HaveCount(2);
        responseDtos.Should().OnlyContain(x =>
            x.CreatedAt >= fromValue && x.CreatedAt <= toValue);
    }

    [Fact]
    public async Task ShouldFilterPetCategoriesByCreatedAtFrom()
    {
        // Arrange
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(1).ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_categoriesRoute}?createdAtFrom={from}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content
            .ReadFromJsonAsync<List<PetCategoryDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterPetCategoriesByCreatedAtTo()
    {
        // Arrange
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("O"));

        // Act
        var response = await Client.GetAsync($"{_categoriesRoute}?createdAtTo={to}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content
            .ReadFromJsonAsync<List<PetCategoryDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }
}
