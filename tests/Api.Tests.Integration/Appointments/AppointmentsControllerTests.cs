using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Appointments;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Appointments;
using Xunit;

namespace Api.Tests.Integration.Appointments;

public class AppointmentsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly AppointmentsTestData _data;
    private readonly string _route;

    public AppointmentsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _data = AppointmentsTestData.Create();
        _route = "appointments";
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
            _data.UpdateAppointment,
            _data.DeleteAppointment);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.ChangeTracker.Clear();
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
    public async Task ShouldCreateAppointment()
    {
        // Arrange
        var request = new CreateAppointmentDto(
            _data.FirstPet.Id.Value,
            _data.FirstVeterinarian.Id.Value,
            DateTime.UtcNow.Date.AddDays(3).AddHours(10),
            30,
            "New appointment",
            "Created by test");

        // Act
        var response = await Client.PostAsJsonAsync(_route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var appointment = await response.Content
            .ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        appointment.Should().NotBeNull();
        appointment!.Pet.Id.Should().Be(_data.FirstPet.Id.Value);
        appointment.Veterinarian.Id.Should().Be(_data.FirstVeterinarian.Id.Value);

        var dbAppointment = await Context.Appointments
            .AsNoTracking()
            .SingleAsync(x => x.Id == new AppointmentId(appointment.Id));
        dbAppointment.Reason.Should().Be(request.Reason);
    }

    [Fact]
    public async Task ShouldNotCreateConflictingAppointment()
    {
        // Arrange
        var request = new CreateAppointmentDto(
            _data.FirstPet.Id.Value,
            _data.FirstVeterinarian.Id.Value,
            _data.FirstAppointment.ScheduledAt.AddMinutes(15),
            30,
            "Conflicting appointment",
            null);

        // Act
        var response = await Client.PostAsJsonAsync(_route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldNotCreateAppointmentForMissingPet()
    {
        // Arrange
        var request = new CreateAppointmentDto(
            Guid.NewGuid(),
            _data.FirstVeterinarian.Id.Value,
            DateTime.UtcNow.Date.AddDays(3).AddHours(11),
            30,
            "Missing pet",
            null);

        // Act
        var response = await Client.PostAsJsonAsync(_route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotCreateAppointmentForMissingVeterinarian()
    {
        // Arrange
        var request = new CreateAppointmentDto(
            _data.FirstPet.Id.Value,
            Guid.NewGuid(),
            DateTime.UtcNow.Date.AddDays(3).AddHours(12),
            30,
            "Missing veterinarian",
            null);

        // Act
        var response = await Client.PostAsJsonAsync(_route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldGetAppointmentById()
    {
        // Arrange
        var route = $"{_route}/{_data.FirstAppointment.Id.Value}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointment = await response.Content
            .ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        appointment.Should().NotBeNull();
        appointment!.Id.Should().Be(_data.FirstAppointment.Id.Value);
        appointment.Pet.Title.Should().Be(_data.FirstPet.Title);
        appointment.Pet.Name.Should().Be(_data.FirstPet.Name);
        appointment.Pet.OwnerId.Should().Be(_data.FirstOwner.Id.Value);
        appointment.Pet.Attributes.Should().Be(_data.FirstPet.Attributes);
        appointment.Veterinarian.FullName.Should().Be(_data.FirstVeterinarian.FullName);
    }

    [Fact]
    public async Task ShouldNotGetAppointmentByIdBecauseNotFound()
    {
        // Arrange
        var route = $"{_route}/{Guid.NewGuid()}";

        // Act
        var response = await Client.GetAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldGetAllAppointments()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(_route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointments = await response.Content
            .ReadFromJsonAsync<List<AppointmentListItemDto>>(JsonOptions);
        appointments.Should().NotBeNull();
        appointments!.Should().Contain(x => x.Id == _data.FirstAppointment.Id.Value);
        appointments.Should().Contain(x => x.Id == _data.SecondAppointment.Id.Value);

        var firstAppointment = appointments
            .Single(x => x.Id == _data.FirstAppointment.Id.Value);
        firstAppointment.Notes.Should().Be(_data.FirstAppointment.Notes);
        firstAppointment.CreatedAt.Should().NotBe(default);
        firstAppointment.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldUpdateAppointment()
    {
        // Arrange
        var route = $"{_route}/{_data.UpdateAppointment.Id.Value}";
        var request = new UpdateAppointmentDto(
            _data.FirstPet.Id.Value,
            _data.FirstVeterinarian.Id.Value,
            _data.UpdateAppointment.ScheduledAt.AddHours(1),
            45,
            "Updated appointment",
            "Updated");

        // Act
        var response = await Client.PutAsJsonAsync(route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointment = await response.Content
            .ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        appointment.Should().NotBeNull();
        appointment!.DurationMinutes.Should().Be(45);
        appointment.Reason.Should().Be(request.Reason);

        var dbAppointment = await Context.Appointments
            .AsNoTracking()
            .SingleAsync(x => x.Id == _data.UpdateAppointment.Id);
        dbAppointment.ScheduledAt.Should().Be(request.ScheduledAt);
        dbAppointment.DurationMinutes.Should().Be(45);
    }

    [Fact]
    public async Task ShouldChangeAppointmentStatus()
    {
        // Arrange
        var route = $"{_route}/{_data.FirstAppointment.Id.Value}/status";
        var request = new UpdateAppointmentStatusDto(AppointmentStatus.Completed);

        // Act
        var response = await Client.PatchAsJsonAsync(route, request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointment = await response.Content
            .ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        appointment.Should().NotBeNull();
        appointment!.Status.Should().Be(AppointmentStatus.Completed);

        var dbAppointment = await Context.Appointments
            .AsNoTracking()
            .SingleAsync(x => x.Id == _data.FirstAppointment.Id);
        dbAppointment.Status.Should().Be(AppointmentStatus.Completed);
    }

    [Fact]
    public async Task ShouldDeleteAppointment()
    {
        // Arrange
        var route = $"{_route}/{_data.DeleteAppointment.Id.Value}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var exists = await Context.Appointments
            .AsNoTracking()
            .AnyAsync(x => x.Id == _data.DeleteAppointment.Id);
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteAppointmentBecauseNotFound()
    {
        // Arrange
        var route = $"{_route}/{Guid.NewGuid()}";

        // Act
        var response = await Client.DeleteAsync(route);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
