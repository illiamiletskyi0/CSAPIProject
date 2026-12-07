using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.MedicalRecords;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.MedicalRecords;
using Xunit;

namespace Api.Tests.Integration.MedicalRecords;

public class MedicalRecordAccessTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly MedicalRecordsTestData _data;
    private readonly string _route;
    private readonly string _createRoute;

    public MedicalRecordAccessTests(IntegrationTestWebFactory factory)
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
    public async Task ShouldReturnOnlyOwnMedicalRecordsForOwner()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(_route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().Contain(x => x.Id == _data.FirstRecord.Id.Value);
        medicalRecords.Should().Contain(x => x.Id == _data.SecondRecord.Id.Value);
        medicalRecords.Should().NotContain(x => x.Id == _data.ThirdRecord.Id.Value);
        medicalRecords.Should().OnlyContain(
            x => x.PetId == _data.FirstPet.Id.Value);
    }

    [Fact]
    public async Task ShouldNotGetOtherOwnerMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"{_route}/{_data.ThirdRecord.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldAllowOwnerToGetOwnMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"{_route}/{_data.FirstRecord.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecord = await response.Content
            .ReadFromJsonAsync<MedicalRecordDto>(JsonOptions);
        medicalRecord.Should().NotBeNull();
        medicalRecord!.Id.Should().Be(_data.FirstRecord.Id.Value);
        medicalRecord.Pet.Id.Should().Be(_data.FirstPet.Id.Value);
    }

    [Fact]
    public async Task ShouldReturnEmptyListForOwnerFilteringAnotherPet()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"{_route}?petId={_data.SecondPet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNotAllowOwnerToCreateMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new CreateMedicalRecordDto(
            _data.FirstVeterinarian.Id.Value,
            null,
            MedicalRecordType.General,
            "Owner record",
            "Owners cannot create medical records.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowVeterinarianToCreateOwnMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new CreateMedicalRecordDto(
            _data.SecondVeterinarian.Id.Value,
            null,
            MedicalRecordType.General,
            "Vet record",
            "Created by the authenticated veterinarian.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var medicalRecord = await response.Content
            .ReadFromJsonAsync<MedicalRecordDto>(JsonOptions);
        medicalRecord.Should().NotBeNull();
        medicalRecord!.Veterinarian.Id.Should().Be(
            _data.FirstVeterinarian.Id.Value);
    }

    [Fact]
    public async Task ShouldNotAllowVeterinarianToCreateRecordForOtherVeterinarianAppointment()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new CreateMedicalRecordDto(
            null,
            _data.OtherVeterinarianAppointment.Id.Value,
            MedicalRecordType.General,
            "Wrong appointment record",
            "This appointment belongs to another veterinarian.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowVeterinarianToUpdateOwnMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new UpdateMedicalRecordDto(
            MedicalRecordType.Treatment,
            "Updated by vet",
            "Updated by the authenticated veterinarian.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await client.PutAsJsonAsync(
            $"{_route}/{_data.FirstRecord.Id.Value}",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ShouldNotAllowVeterinarianToUpdateOtherVeterinarianMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        var request = new UpdateMedicalRecordDto(
            MedicalRecordType.Treatment,
            "Updated other record",
            "This record belongs to another veterinarian.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await client.PutAsJsonAsync(
            $"{_route}/{_data.ThirdRecord.Id.Value}",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldNotAllowVeterinarianToDeleteOtherVeterinarianMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.DeleteAsync(
            $"{_route}/{_data.ThirdRecord.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowReceptionistToReadMedicalRecords()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Receptionist",
            "receptionist@example.com",
            "receptionist-user");
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(_route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicalRecords = await response.Content
            .ReadFromJsonAsync<List<MedicalRecordListItemDto>>(JsonOptions);
        medicalRecords.Should().NotBeNull();
        medicalRecords!.Should().Contain(x => x.Id == _data.FirstRecord.Id.Value);
        medicalRecords.Should().Contain(x => x.Id == _data.ThirdRecord.Id.Value);
    }

    [Fact]
    public async Task ShouldNotAllowReceptionistToCreateMedicalRecord()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Receptionist",
            "receptionist@example.com",
            "receptionist-user");
        using var client = CreateClient(factory);

        var request = new CreateMedicalRecordDto(
            _data.FirstVeterinarian.Id.Value,
            null,
            MedicalRecordType.General,
            "Receptionist record",
            "Receptionists cannot create medical records.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowManagerToCreateMedicalRecordForAnyVeterinarian()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Manager",
            "manager@example.com",
            "manager-user");
        using var client = CreateClient(factory);

        var request = new CreateMedicalRecordDto(
            _data.SecondVeterinarian.Id.Value,
            null,
            MedicalRecordType.General,
            "Manager record",
            "Created by a manager for another veterinarian.",
            DateTime.UtcNow.AddMinutes(-5));

        // Act
        var response = await client.PostAsJsonAsync(
            _createRoute,
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var medicalRecord = await response.Content
            .ReadFromJsonAsync<MedicalRecordDto>(JsonOptions);
        medicalRecord.Should().NotBeNull();
        medicalRecord!.Veterinarian.Id.Should().Be(
            _data.SecondVeterinarian.Id.Value);
    }

    private static HttpClient CreateClient(
        WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TestAuthHandler.SchemeName);
        return client;
    }
}
