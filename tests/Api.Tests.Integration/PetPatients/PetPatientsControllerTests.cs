using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.PetPatients;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.PetPatients;
using Xunit;

namespace Api.Tests.Integration.PetPatients;

public class PetPatientsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly PetPatient _firstTestPetPatient;
    private readonly PetPatient _secondTestPetPatient;
    private readonly PetPatient _thirdTestPetPatient;

    private readonly string _createPetPatientRoute;
    private readonly string _updatePetPatientRoute;

    public PetPatientsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstTestPetPatient = PetPatientsTestData.FirstTestPetPatient();
        _secondTestPetPatient = PetPatientsTestData.SecondTestPetPatient();
        _thirdTestPetPatient = PetPatientsTestData.ThirdTestPetPatient();

        _createPetPatientRoute = "pet-patients";
        _updatePetPatientRoute = $"pet-patients/{_secondTestPetPatient.Id}";
    }

    public async Task InitializeAsync()
    {
        await Context.PetPatients.AddAsync(_secondTestPetPatient);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.PetPatients.RemoveRange(Context.PetPatients);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldCreatePetPatient()
    {
        // Arrange
        var request = new CreatePetPatientDto(
            _firstTestPetPatient.MicrochipId,
            _firstTestPetPatient.Description,
            _firstTestPetPatient.Name,
            _firstTestPetPatient.Species,
            _firstTestPetPatient.AgeYears,
            _firstTestPetPatient.IsVaccinated,
            _firstTestPetPatient.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_createPetPatientRoute, request, JsonOptions);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        var responseDto = await response.Content.ReadFromJsonAsync<PetPatientDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.MicrochipId.Should().Be(request.MicrochipId);
        responseDto.Description.Should().Be(request.Description);
        responseDto.Name.Should().Be(request.Name);
        responseDto.Species.Should().Be(request.Species);
        responseDto.AgeYears.Should().Be(request.AgeYears);
        responseDto.IsVaccinated.Should().Be(request.IsVaccinated);
        responseDto.Attributes.Should().Be(request.Attributes);
        responseDto.UpdatedAt.Should().BeNull();

        var dbPetPatient = await Context.PetPatients.FirstOrDefaultAsync(x =>
            x.Id == new PetPatientId(responseDto.Id));

        dbPetPatient.Should().NotBeNull();
        dbPetPatient!.MicrochipId.Should().Be(request.MicrochipId);
        dbPetPatient.Description.Should().Be(request.Description);
        dbPetPatient.Name.Should().Be(request.Name);
        dbPetPatient.Species.Should().Be(request.Species);
        dbPetPatient.AgeYears.Should().Be(request.AgeYears);
        dbPetPatient.IsVaccinated.Should().Be(request.IsVaccinated);
        dbPetPatient.Attributes.Should().Be(request.Attributes);
        dbPetPatient.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotCreatePetPatientBecauseMicrochipIdAlreadyTaken()
    {
        // Arrange
        var request = new CreatePetPatientDto(
            _secondTestPetPatient.MicrochipId,
            _secondTestPetPatient.Description,
            _secondTestPetPatient.Name,
            _secondTestPetPatient.Species,
            _secondTestPetPatient.AgeYears,
            _secondTestPetPatient.IsVaccinated,
            _secondTestPetPatient.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_createPetPatientRoute, request, JsonOptions);

        // Assert
        response.IsSuccessStatusCode.Should().BeFalse();

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbPetPatient =
            await Context.PetPatients.SingleAsync(x => x.MicrochipId == _secondTestPetPatient.MicrochipId);
        dbPetPatient.Id.Should().Be(_secondTestPetPatient.Id);
    }

    [Fact]
    public async Task ShouldNotCreatePetPatientBecauseRequestIsInvalid()
    {
        // Arrange
        var request = new CreatePetPatientDto(
            _firstTestPetPatient.MicrochipId,
            _firstTestPetPatient.Description,
            _firstTestPetPatient.Name,
            _firstTestPetPatient.Species,
            0,
            _firstTestPetPatient.IsVaccinated,
            _firstTestPetPatient.Attributes);

        // Act
        var response = await Client.PostAsJsonAsync(_createPetPatientRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.PetPatients.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldUpdatePetPatient()
    {
        // Arrange
        var request = new UpdatePetPatientDto(
            _thirdTestPetPatient.MicrochipId,
            _thirdTestPetPatient.Description,
            _thirdTestPetPatient.Name,
            _thirdTestPetPatient.Species,
            _thirdTestPetPatient.AgeYears,
            _thirdTestPetPatient.IsVaccinated,
            _thirdTestPetPatient.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync(_updatePetPatientRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<PetPatientDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestPetPatient.Id.Value);
        responseDto.MicrochipId.Should().Be(request.MicrochipId);
        responseDto.Description.Should().Be(request.Description);
        responseDto.Name.Should().Be(request.Name);
        responseDto.Species.Should().Be(request.Species);
        responseDto.AgeYears.Should().Be(request.AgeYears);
        responseDto.IsVaccinated.Should().Be(request.IsVaccinated);
        responseDto.Attributes.Should().Be(request.Attributes);
        responseDto.UpdatedAt.Should().NotBeNull();
        responseDto.UpdatedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);

        var dbPetPatient = await Context.PetPatients.FirstOrDefaultAsync(x => x.Id == _secondTestPetPatient.Id);
        dbPetPatient.Should().NotBeNull();
        dbPetPatient!.MicrochipId.Should().Be(request.MicrochipId);
        dbPetPatient.Description.Should().Be(request.Description);
        dbPetPatient.Name.Should().Be(request.Name);
        dbPetPatient.Species.Should().Be(request.Species);
        dbPetPatient.AgeYears.Should().Be(request.AgeYears);
        dbPetPatient.IsVaccinated.Should().Be(request.IsVaccinated);
        dbPetPatient.Attributes.Should().Be(request.Attributes);
        dbPetPatient.UpdatedAt.Should().NotBeNull();
        dbPetPatient.UpdatedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task ShouldNotUpdatePetPatientBecauseMicrochipIdAlreadyTaken()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();

        var request = new UpdatePetPatientDto(
            _firstTestPetPatient.MicrochipId,
            _firstTestPetPatient.Description,
            _firstTestPetPatient.Name,
            _firstTestPetPatient.Species,
            _firstTestPetPatient.AgeYears,
            _firstTestPetPatient.IsVaccinated,
            _firstTestPetPatient.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync(_updatePetPatientRoute, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbPetPatients = await Context.PetPatients.AsNoTracking().ToListAsync();
        dbPetPatients.Should().HaveCount(2);

        var unchangedPetPatient = dbPetPatients.Single(x => x.Id == _firstTestPetPatient.Id);
        unchangedPetPatient.MicrochipId.Should().Be(_firstTestPetPatient.MicrochipId);
        unchangedPetPatient.Description.Should().Be(_firstTestPetPatient.Description);
        unchangedPetPatient.Name.Should().Be(_firstTestPetPatient.Name);
        unchangedPetPatient.Species.Should().Be(_firstTestPetPatient.Species);
        unchangedPetPatient.AgeYears.Should().Be(_firstTestPetPatient.AgeYears);
        unchangedPetPatient.IsVaccinated.Should().Be(_firstTestPetPatient.IsVaccinated);
        unchangedPetPatient.Attributes.Should().Be(_firstTestPetPatient.Attributes);
        unchangedPetPatient.UpdatedAt.Should().BeNull();

        var unchangedUpdatedPetPatient = dbPetPatients.Single(x => x.Id == _secondTestPetPatient.Id);
        unchangedUpdatedPetPatient.MicrochipId.Should().Be(_secondTestPetPatient.MicrochipId);
        unchangedUpdatedPetPatient.Description.Should().Be(_secondTestPetPatient.Description);
        unchangedUpdatedPetPatient.Name.Should().Be(_secondTestPetPatient.Name);
        unchangedUpdatedPetPatient.Species.Should().Be(_secondTestPetPatient.Species);
        unchangedUpdatedPetPatient.AgeYears.Should().Be(_secondTestPetPatient.AgeYears);
        unchangedUpdatedPetPatient.IsVaccinated.Should().Be(_secondTestPetPatient.IsVaccinated);
        unchangedUpdatedPetPatient.Attributes.Should().Be(_secondTestPetPatient.Attributes);
        unchangedUpdatedPetPatient.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotUpdatePetPatientBecausePetPatientNotFound()
    {
        // Arrange
        var request = new UpdatePetPatientDto(
            _thirdTestPetPatient.MicrochipId,
            _thirdTestPetPatient.Description,
            _thirdTestPetPatient.Name,
            _thirdTestPetPatient.Species,
            _thirdTestPetPatient.AgeYears,
            _thirdTestPetPatient.IsVaccinated,
            _thirdTestPetPatient.Attributes);

        // Act
        var response = await Client.PutAsJsonAsync($"pet-patients/{Guid.NewGuid()}", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dbPetPatients = await Context.PetPatients.AsNoTracking().ToListAsync();
        dbPetPatients.Should().ContainSingle();
        dbPetPatients[0].Id.Should().Be(_secondTestPetPatient.Id);
        dbPetPatients[0].MicrochipId.Should().Be(_secondTestPetPatient.MicrochipId);
        dbPetPatients[0].Description.Should().Be(_secondTestPetPatient.Description);
        dbPetPatients[0].Name.Should().Be(_secondTestPetPatient.Name);
        dbPetPatients[0].Species.Should().Be(_secondTestPetPatient.Species);
        dbPetPatients[0].AgeYears.Should().Be(_secondTestPetPatient.AgeYears);
        dbPetPatients[0].IsVaccinated.Should().Be(_secondTestPetPatient.IsVaccinated);
        dbPetPatients[0].Attributes.Should().Be(_secondTestPetPatient.Attributes);
        dbPetPatients[0].UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldDeletePetPatient()
    {
        // Arrange

        // Act
        var response = await Client.DeleteAsync(_updatePetPatientRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Context.PetPatients.AsNoTracking().AnyAsync(x => x.Id == _secondTestPetPatient.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeletePetPatientBecausePetPatientNotFound()
    {
        // Arrange

        // Act
        var response = await Client.DeleteAsync($"pet-patients/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dbPetPatient = await Context.PetPatients.AsNoTracking().SingleAsync();
        dbPetPatient.Id.Should().Be(_secondTestPetPatient.Id);
        dbPetPatient.MicrochipId.Should().Be(_secondTestPetPatient.MicrochipId);
        dbPetPatient.Description.Should().Be(_secondTestPetPatient.Description);
        dbPetPatient.Name.Should().Be(_secondTestPetPatient.Name);
        dbPetPatient.Species.Should().Be(_secondTestPetPatient.Species);
        dbPetPatient.AgeYears.Should().Be(_secondTestPetPatient.AgeYears);
        dbPetPatient.IsVaccinated.Should().Be(_secondTestPetPatient.IsVaccinated);
        dbPetPatient.Attributes.Should().Be(_secondTestPetPatient.Attributes);
        dbPetPatient.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldGetAllPetPatients()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync("pet-patients");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().HaveCount(2);

        var firstDto = responseDtos.Single(x => x.Id == _firstTestPetPatient.Id.Value);
        firstDto.MicrochipId.Should().Be(_firstTestPetPatient.MicrochipId);
        firstDto.Description.Should().Be(_firstTestPetPatient.Description);
        firstDto.Name.Should().Be(_firstTestPetPatient.Name);
        firstDto.Species.Should().Be(_firstTestPetPatient.Species);
        firstDto.AgeYears.Should().Be(_firstTestPetPatient.AgeYears);
        firstDto.IsVaccinated.Should().Be(_firstTestPetPatient.IsVaccinated);
        firstDto.Attributes.Should().Be(_firstTestPetPatient.Attributes);
        firstDto.UpdatedAt.Should().BeNull();

        var secondDto = responseDtos.Single(x => x.Id == _secondTestPetPatient.Id.Value);
        secondDto.MicrochipId.Should().Be(_secondTestPetPatient.MicrochipId);
        secondDto.Description.Should().Be(_secondTestPetPatient.Description);
        secondDto.Name.Should().Be(_secondTestPetPatient.Name);
        secondDto.Species.Should().Be(_secondTestPetPatient.Species);
        secondDto.AgeYears.Should().Be(_secondTestPetPatient.AgeYears);
        secondDto.IsVaccinated.Should().Be(_secondTestPetPatient.IsVaccinated);
        secondDto.Attributes.Should().Be(_secondTestPetPatient.Attributes);
        secondDto.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldGetAllPetPatientsWhenThereAreNone()
    {
        // Arrange
        Context.PetPatients.RemoveRange(Context.PetPatients);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        // Act
        var response = await Client.GetAsync("pet-patients");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldGetPetPatientById()
    {
        // Arrange
        var route = $"pet-patients/{_secondTestPetPatient.Id.Value}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<PetPatientDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(_secondTestPetPatient.Id.Value);
        responseDto.MicrochipId.Should().Be(_secondTestPetPatient.MicrochipId);
        responseDto.Description.Should().Be(_secondTestPetPatient.Description);
        responseDto.Name.Should().Be(_secondTestPetPatient.Name);
        responseDto.Species.Should().Be(_secondTestPetPatient.Species);
        responseDto.AgeYears.Should().Be(_secondTestPetPatient.AgeYears);
        responseDto.IsVaccinated.Should().Be(_secondTestPetPatient.IsVaccinated);
        responseDto.Attributes.Should().Be(_secondTestPetPatient.Attributes);
        responseDto.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotGetPetPatientByIdBecausePetPatientNotFound()
    {
        // Arrange
        var route = $"pet-patients/{Guid.NewGuid()}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByMicrochipId()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetPatientDto(MicrochipId: "9876");

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x =>
            x.MicrochipId.Contains("9876", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByName()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetPatientDto(Name: "fluf");

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x =>
            x.Name.Contains("fluf", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ShouldFilterPetPatientsBySpecies()
    {
        // Arrange
        await Context.PetPatients.AddRangeAsync(_firstTestPetPatient, _thirdTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetPatientDto(Species: Species.Dog);

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().HaveCount(2);
        filteredDtos.Should().OnlyContain(x => x.Species == Species.Dog);
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByAgeYearsFrom()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetPatientDto(AgeYearsFrom: 3);

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x => x.AgeYears >= 3);
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByAgeYearsTo()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetPatientDto(AgeYearsTo: 2);

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x => x.AgeYears <= 2);
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByAgeYearsRange()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetPatientDto(AgeYearsFrom: 2, AgeYearsTo: 3);

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().HaveCount(2);
        filteredDtos.Should().OnlyContain(x => x.AgeYears >= 2 && x.AgeYears <= 3);
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByIsVaccinated()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var request = new SearchPetPatientDto(IsVaccinated: false);

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().ContainSingle();
        filteredDtos.Should().OnlyContain(x => !x.IsVaccinated);
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByCreatedAtFrom()
    {
        // Arrange
        var request = new SearchPetPatientDto(CreatedAtFrom: DateTime.UtcNow.AddDays(1));

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByCreatedAtTo()
    {
        // Arrange
        var request = new SearchPetPatientDto(CreatedAtTo: DateTime.UtcNow.AddDays(-1));

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        responseDtos!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterPetPatientsByCreatedAtRange()
    {
        // Arrange
        await Context.PetPatients.AddAsync(_firstTestPetPatient);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var from = DateTime.UtcNow.AddDays(-1);
        var to = DateTime.UtcNow.AddDays(1);
        var request = new SearchPetPatientDto(CreatedAtFrom: from, CreatedAtTo: to);

        // Act
        var response = await Client.PostAsJsonAsync("filter", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDtos = await response.Content.ReadFromJsonAsync<List<PetPatientDto>>(JsonOptions);
        responseDtos.Should().NotBeNull();
        var filteredDtos = responseDtos!;
        filteredDtos.Should().HaveCount(2);
        filteredDtos.Should().OnlyContain(x => x.CreatedAt >= from && x.CreatedAt <= to);
    }
}