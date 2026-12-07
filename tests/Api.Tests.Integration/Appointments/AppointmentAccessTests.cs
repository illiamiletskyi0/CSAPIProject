using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Appointments;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Appointments;
using Xunit;

namespace Api.Tests.Integration.Appointments;

public class AppointmentAccessTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly AppointmentsTestData _data;

    public AppointmentAccessTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _data = AppointmentsTestData.Create();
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
    public async Task ShouldReturnOnlyOwnAppointmentsForOwner()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync("appointments");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointments = await response.Content
            .ReadFromJsonAsync<List<AppointmentListItemDto>>(JsonOptions);
        appointments.Should().NotBeNull();
        appointments!.Should().Contain(x => x.Id == _data.FirstAppointment.Id.Value);
        appointments.Should().NotContain(x => x.Id == _data.SecondAppointment.Id.Value);
    }

    [Fact]
    public async Task ShouldNotExposeOtherOwnerAppointmentsWhenFiltering()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"appointments?petId={_data.SecondPet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointments = await response.Content
            .ReadFromJsonAsync<List<AppointmentListItemDto>>(JsonOptions);
        appointments.Should().NotBeNull();
        appointments!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNotGetOtherOwnerAppointment()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"appointments/{_data.SecondAppointment.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldReturnOnlyOwnAppointmentsForVeterinarian()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync("appointments");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointments = await response.Content
            .ReadFromJsonAsync<List<AppointmentListItemDto>>(JsonOptions);
        appointments.Should().NotBeNull();
        appointments!.Should().Contain(x => x.Id == _data.FirstAppointment.Id.Value);
        appointments.Should().NotContain(x => x.Id == _data.SecondAppointment.Id.Value);
    }

    [Fact]
    public async Task ShouldNotExposeOtherVeterinarianAppointmentsWhenFiltering()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"appointments?veterinarianId={_data.SecondVeterinarian.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appointments = await response.Content
            .ReadFromJsonAsync<List<AppointmentListItemDto>>(JsonOptions);
        appointments.Should().NotBeNull();
        appointments!.Should().Contain(x => x.Id == _data.FirstAppointment.Id.Value);
        appointments.Should().NotContain(x => x.Id == _data.SecondAppointment.Id.Value);
        appointments.Should().OnlyContain(
            x => x.VeterinarianId == _data.FirstVeterinarian.Id.Value);
    }

    [Fact]
    public async Task ShouldNotGetOtherVeterinarianAppointment()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);

        // Act
        var response = await client.GetAsync(
            $"appointments/{_data.SecondAppointment.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldAllowVeterinarianToCompleteOwnAppointment()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);
        var request = new UpdateAppointmentStatusDto(AppointmentStatus.Completed);

        // Act
        var response = await client.PatchAsJsonAsync(
            $"appointments/{_data.FirstAppointment.Id.Value}/status",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dbAppointment = await Context.Appointments
            .AsNoTracking()
            .SingleAsync(x => x.Id == _data.FirstAppointment.Id);
        dbAppointment.Status.Should().Be(AppointmentStatus.Completed);
    }

    [Fact]
    public async Task ShouldNotAllowVeterinarianToChangeOtherAppointment()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);
        var request = new UpdateAppointmentStatusDto(AppointmentStatus.Completed);

        // Act
        var response = await client.PatchAsJsonAsync(
            $"appointments/{_data.SecondAppointment.Id.Value}/status",
            request,
            JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldNotAllowVeterinarianToCreateAppointment()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "Veterinarian",
            _data.FirstVeterinarian.Email!,
            _data.FirstVeterinarian.ExternalUserId!);
        using var client = CreateClient(factory);
        var request = new CreateAppointmentDto(
            _data.FirstPet.Id.Value,
            _data.FirstVeterinarian.Id.Value,
            DateTime.UtcNow.Date.AddDays(4).AddHours(10),
            30,
            "Vet create attempt",
            null);

        // Act
        var response = await client.PostAsJsonAsync("appointments", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldNotAllowOwnerToCreateAppointment()
    {
        // Arrange
        using var factory = Factory.WithTestAuth(
            "",
            _data.FirstOwner.Email!,
            _data.FirstOwner.ExternalUserId!);
        using var client = CreateClient(factory);
        var request = new CreateAppointmentDto(
            _data.FirstPet.Id.Value,
            _data.FirstVeterinarian.Id.Value,
            DateTime.UtcNow.Date.AddDays(4).AddHours(11),
            30,
            "Owner create attempt",
            null);

        // Act
        var response = await client.PostAsJsonAsync("appointments", request, JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ShouldAllowReceptionistToManageAppointments()
    {
        // Arrange
        using var factory = Factory.WithTestAuth("Receptionist");
        using var client = CreateClient(factory);
        var request = new CreateAppointmentDto(
            _data.FirstPet.Id.Value,
            _data.FirstVeterinarian.Id.Value,
            DateTime.UtcNow.Date.AddDays(4).AddHours(12),
            30,
            "Receptionist appointment",
            null);

        // Act
        var listResponse = await client.GetAsync("appointments");
        var createResponse = await client.PostAsJsonAsync(
            "appointments",
            request,
            JsonOptions);

        // Assert
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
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
