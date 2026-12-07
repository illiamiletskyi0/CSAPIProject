using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Appointments;
using Domain.MedicalRecords;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.MedicalRecords;
using Xunit;

namespace Api.Tests.Integration.MedicalRecords;

public class MedicalRecordsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly MedicalRecordsTestData _data;
    private readonly string _route;
    private readonly string _createRoute;

    public MedicalRecordsControllerTests(IntegrationTestWebFactory factory)
        : base(factory)
    {
        _data = MedicalRecordsTestData.Create();
        _route = "medical-records";
        _createRoute = $"pets/{_data.FirstPet.Id.Value}/medical-records";
    }

    public async Task InitializeAsync()
    {
        await Context.Owners.AddRangeAsync(_data.FirstOwner, _data.SecondOwner);
        await Context.Veterinarians.AddRangeAsync(
            _data.FirstVeterinarian,
            _data.SecondVeterinarian);
        await Context.Pets.AddRangeAsync(_data.FirstPet, _data.SecondPet);
        await Context.Appointments.AddRangeAsync(
            _data.FirstAppointment,
            _data.SecondAppointment,
            _data.OtherVeterinarianAppointment);
        await Context.MedicalRecords.AddRangeAsync(
            _data.FirstRecord,
            _data.SecondRecord,
            _data.ThirdRecord);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.ChangeTracker.Clear();
        Context.MedicalRecords.RemoveRange(Context.MedicalRecords);
        await Context.SaveChangesAsync();

        Context.Appointments.RemoveRange(Context.Appointments);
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
    public async Task ShouldCreateMedicalRecord()
    {
        // Arrange
        var request = new CreateMedicalRecordDto(
            _data.FirstVeterinarian.Id.Value,
            _data.FirstAppointment.Id.Value,
            MedicalRecordType.Vaccination,
            "Booster shot",
            "Annual booster vaccination.",
            DateTime.UtcNow.AddMinutes(-5),
            DateTime.UtcNow.AddDays(365));

        // Act
        var response = await Client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var medicalRecord = await response.Content
            .ReadFromJsonAsync<MedicalRecordDto>(JsonOptions);
        medicalRecord.Should().NotBeNull();
        medicalRecord!.Pet.Id.Should().Be(_data.FirstPet.Id.Value);
        medicalRecord.Veterinarian.Id.Should().Be(_data.FirstVeterinarian.Id.Value);
        medicalRecord.AppointmentId.Should().Be(_data.FirstAppointment.Id.Value);
        medicalRecord.Type.Should().Be(MedicalRecordType.Vaccination);
        medicalRecord.Title.Should().Be(request.Title);

        var dbMedicalRecord = await Context.MedicalRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == new MedicalRecordId(medicalRecord.Id));
        dbMedicalRecord.PetId.Should().Be(_data.FirstPet.Id);
        dbMedicalRecord.VeterinarianId.Should().Be(_data.FirstVeterinarian.Id);
        dbMedicalRecord.AppointmentId.Should().Be(_data.FirstAppointment.Id);
        dbMedicalRecord.Title.Should().Be(request.Title);
        dbMedicalRecord.Description.Should().Be(request.Description);
        dbMedicalRecord.RecordedAt.Should().BeCloseTo(
            request.RecordedAt,
            TimeSpan.FromMilliseconds(1));
        dbMedicalRecord.NextDueAt.Should().NotBeNull();
        dbMedicalRecord.NextDueAt!.Value.Should().BeCloseTo(
            request.NextDueAt!.Value,
            TimeSpan.FromMilliseconds(1));
        dbMedicalRecord.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldCreateMedicalRecordWithoutAppointment()
    {
        // Arrange
        var request = new CreateMedicalRecordDto(
            _data.FirstVeterinarian.Id.Value,
            null,
            MedicalRecordType.General,
            "Walk-in checkup",
            "General examination without an appointment.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await Client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var medicalRecord = await response.Content
            .ReadFromJsonAsync<MedicalRecordDto>(JsonOptions);
        medicalRecord.Should().NotBeNull();
        medicalRecord!.AppointmentId.Should().BeNull();

        var exists = await Context.MedicalRecords
            .AsNoTracking()
            .AnyAsync(x => x.Id == new MedicalRecordId(medicalRecord.Id));
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldNotCreateMedicalRecordForMissingPet()
    {
        // Arrange
        var route = $"pets/{Guid.NewGuid()}/medical-records";
        var request = new CreateMedicalRecordDto(
            _data.FirstVeterinarian.Id.Value,
            null,
            MedicalRecordType.General,
            "Missing pet record",
            "This pet does not exist.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await Client.PostAsJsonAsync(route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotCreateMedicalRecordForMissingVeterinarian()
    {
        // Arrange
        var request = new CreateMedicalRecordDto(
            Guid.NewGuid(),
            null,
            MedicalRecordType.General,
            "Missing vet record",
            "This veterinarian does not exist.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await Client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotCreateMedicalRecordWithoutVeterinarianForStaff()
    {
        // Arrange
        var request = new CreateMedicalRecordDto(
            null,
            null,
            MedicalRecordType.General,
            "No vet record",
            "Staff must specify a veterinarian.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await Client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNotCreateMedicalRecordForMissingAppointment()
    {
        // Arrange
        var request = new CreateMedicalRecordDto(
            _data.FirstVeterinarian.Id.Value,
            Guid.NewGuid(),
            MedicalRecordType.General,
            "Missing appointment record",
            "This appointment does not exist.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await Client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotCreateMedicalRecordForAppointmentOfAnotherPet()
    {
        // Arrange
        var request = new CreateMedicalRecordDto(
            _data.SecondVeterinarian.Id.Value,
            _data.SecondAppointment.Id.Value,
            MedicalRecordType.General,
            "Wrong pet appointment",
            "The appointment belongs to another pet.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await Client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldNotCreateMedicalRecordWithInvalidRequest()
    {
        // Arrange
        var request = new CreateMedicalRecordDto(
            _data.FirstVeterinarian.Id.Value,
            null,
            MedicalRecordType.General,
            "x",
            "y",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(-1));

        // Act
        var response = await Client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldGetAllMedicalRecords()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(_route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().Contain(x => x.Id == _data.FirstRecord.Id.Value);
        medicalRecords.Should().Contain(x => x.Id == _data.SecondRecord.Id.Value);
        medicalRecords.Should().Contain(x => x.Id == _data.ThirdRecord.Id.Value);
    }

    [Fact]
    public async Task ShouldFilterMedicalRecordsByType()
    {
        // Arrange
        var route = $"{_route}?type=Vaccination";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().ContainSingle();
        medicalRecords[0].Id.Should().Be(_data.FirstRecord.Id.Value);
        medicalRecords.Should().OnlyContain(
            x => x.Type == MedicalRecordType.Vaccination);
    }

    [Fact]
    public async Task ShouldFilterMedicalRecordsByPet()
    {
        // Arrange
        var route = $"{_route}?petId={_data.FirstPet.Id.Value}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().HaveCount(2);
        medicalRecords.Should().OnlyContain(
            x => x.PetId == _data.FirstPet.Id.Value);
    }

    [Fact]
    public async Task ShouldFilterMedicalRecordsByVeterinarian()
    {
        // Arrange
        var route = $"{_route}?veterinarianId={_data.FirstVeterinarian.Id.Value}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().HaveCount(2);
        medicalRecords.Should().OnlyContain(
            x => x.VeterinarianId == _data.FirstVeterinarian.Id.Value);
    }

    [Fact]
    public async Task ShouldFilterMedicalRecordsByAppointment()
    {
        // Arrange
        var route = $"{_route}?appointmentId={_data.FirstAppointment.Id.Value}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().ContainSingle();
        medicalRecords[0].Id.Should().Be(_data.FirstRecord.Id.Value);
    }

    [Fact]
    public async Task ShouldFilterMedicalRecordsByRecordedAtRange()
    {
        // Arrange
        var fromValue = _data.FirstRecord.RecordedAt.AddMinutes(-1);
        var toValue = _data.FirstRecord.RecordedAt.AddMinutes(1);
        var from = Uri.EscapeDataString(fromValue.ToString("O"));
        var to = Uri.EscapeDataString(toValue.ToString("O"));
        var route = $"{_route}?recordedAtFrom={from}&recordedAtTo={to}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().ContainSingle();
        medicalRecords[0].Id.Should().Be(_data.FirstRecord.Id.Value);
        medicalRecords.Should().OnlyContain(x =>
            x.RecordedAt >= fromValue && x.RecordedAt <= toValue);
    }

    [Fact]
    public async Task ShouldFilterMedicalRecordsByNextDueAtRange()
    {
        // Arrange
        var nextDueAt = _data.FirstRecord.NextDueAt!.Value;
        var from = Uri.EscapeDataString(nextDueAt.AddMinutes(-1).ToString("O"));
        var to = Uri.EscapeDataString(nextDueAt.AddMinutes(1).ToString("O"));
        var route = $"{_route}?nextDueAtFrom={from}&nextDueAtTo={to}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().ContainSingle();
        medicalRecords[0].Id.Should().Be(_data.FirstRecord.Id.Value);
    }

    [Fact]
    public async Task ShouldFilterMedicalRecordsByTitle()
    {
        // Arrange
        var route = $"{_route}?title=annual";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().ContainSingle();
        medicalRecords[0].Id.Should().Be(_data.FirstRecord.Id.Value);
    }

    [Fact]
    public async Task ShouldGetMedicalRecordById()
    {
        // Arrange
        var route = $"{_route}/{_data.FirstRecord.Id.Value}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecord = await response.Content
            .ReadFromJsonAsync<MedicalRecordDto>(JsonOptions);
        medicalRecord.Should().NotBeNull();
        medicalRecord!.Id.Should().Be(_data.FirstRecord.Id.Value);
        medicalRecord.Pet.Id.Should().Be(_data.FirstPet.Id.Value);
        medicalRecord.Pet.Name.Should().Be(_data.FirstPet.Name);
        medicalRecord.Veterinarian.Id.Should().Be(_data.FirstVeterinarian.Id.Value);
        medicalRecord.Veterinarian.FullName.Should().Be(
            _data.FirstVeterinarian.FullName);
        medicalRecord.AppointmentId.Should().Be(_data.FirstAppointment.Id.Value);
    }

    [Fact]
    public async Task ShouldNotGetMedicalRecordByIdBecauseNotFound()
    {
        // Arrange
        var route = $"{_route}/{Guid.NewGuid()}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldUpdateMedicalRecord()
    {
        // Arrange
        var route = $"{_route}/{_data.FirstRecord.Id.Value}";
        var request = new UpdateMedicalRecordDto(
            MedicalRecordType.Treatment,
            "Updated treatment",
            "Updated treatment description.",
            DateTime.UtcNow.AddMinutes(-5),
            DateTime.UtcNow.AddDays(30));

        // Act
        var response = await Client.PutAsJsonAsync(route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecord = await response.Content
            .ReadFromJsonAsync<MedicalRecordDto>(JsonOptions);
        medicalRecord.Should().NotBeNull();
        medicalRecord!.Type.Should().Be(request.Type);
        medicalRecord.Title.Should().Be(request.Title);
        medicalRecord.Description.Should().Be(request.Description);
        medicalRecord.RecordedAt.Should().Be(request.RecordedAt);
        medicalRecord.NextDueAt.Should().Be(request.NextDueAt);
        medicalRecord.UpdatedAt.Should().NotBeNull();
        medicalRecord.Pet.Id.Should().Be(_data.FirstPet.Id.Value);
        medicalRecord.Veterinarian.Id.Should().Be(_data.FirstVeterinarian.Id.Value);
        medicalRecord.AppointmentId.Should().Be(_data.FirstAppointment.Id.Value);

        var dbMedicalRecord = await Context.MedicalRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == _data.FirstRecord.Id);
        dbMedicalRecord.Type.Should().Be(request.Type);
        dbMedicalRecord.Title.Should().Be(request.Title);
        dbMedicalRecord.Description.Should().Be(request.Description);
        dbMedicalRecord.RecordedAt.Should().BeCloseTo(
            request.RecordedAt,
            TimeSpan.FromMilliseconds(1));
        dbMedicalRecord.NextDueAt.Should().NotBeNull();
        dbMedicalRecord.NextDueAt!.Value.Should().BeCloseTo(
            request.NextDueAt!.Value,
            TimeSpan.FromMilliseconds(1));
        dbMedicalRecord.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldNotUpdateMedicalRecordBecauseNotFound()
    {
        // Arrange
        var route = $"{_route}/{Guid.NewGuid()}";
        var request = new UpdateMedicalRecordDto(
            MedicalRecordType.General,
            "Missing record",
            "This record does not exist.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await Client.PutAsJsonAsync(route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdateMedicalRecordWithInvalidRequest()
    {
        // Arrange
        var route = $"{_route}/{_data.FirstRecord.Id.Value}";
        var request = new UpdateMedicalRecordDto(
            MedicalRecordType.General,
            "x",
            "y",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(-1));

        // Act
        var response = await Client.PutAsJsonAsync(route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldDeleteMedicalRecord()
    {
        // Arrange
        var route = $"{_route}/{_data.SecondRecord.Id.Value}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var exists = await Context.MedicalRecords
            .AsNoTracking()
            .AnyAsync(x => x.Id == _data.SecondRecord.Id);
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteMedicalRecordBecauseNotFound()
    {
        // Arrange
        var route = $"{_route}/{Guid.NewGuid()}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldSetAppointmentIdToNullWhenAppointmentIsDeleted()
    {
        // Arrange
        var route = $"appointments/{_data.FirstAppointment.Id.Value}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        Context.ChangeTracker.Clear();
        var medicalRecord = await Context.MedicalRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == _data.FirstRecord.Id);
        medicalRecord.AppointmentId.Should().BeNull();
    }

    [Fact]
    public async Task ShouldCascadeDeleteMedicalRecordsWhenPetIsDeleted()
    {
        // Arrange
        var route = $"pets/{_data.FirstPet.Id.Value}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        Context.ChangeTracker.Clear();
        var exists = await Context.MedicalRecords
            .AsNoTracking()
            .AnyAsync(x => x.PetId == _data.FirstPet.Id);
        exists.Should().BeFalse();
    }
}
