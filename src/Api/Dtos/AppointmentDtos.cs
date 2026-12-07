using Domain.Appointments;
using Domain.Pets;
using Domain.Veterinarians;

namespace Api.Dtos;

public record AppointmentListItemDto(
    Guid Id,
    Guid PetId,
    Guid VeterinarianId,
    DateTime ScheduledAt,
    int DurationMinutes,
    AppointmentStatus Status,
    string Reason,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static AppointmentListItemDto FromDomainModel(Appointment appointment)
        => new(
            appointment.Id.Value,
            appointment.PetId.Value,
            appointment.VeterinarianId.Value,
            appointment.ScheduledAt,
            appointment.DurationMinutes,
            appointment.Status,
            appointment.Reason,
            appointment.Notes,
            appointment.CreatedAt,
            appointment.UpdatedAt);
}

public record AppointmentPetDto(
    Guid Id,
    string Title,
    Guid OwnerId,
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    PetAttributes Attributes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static AppointmentPetDto FromDomainModel(Pet pet)
        => new(
            pet.Id.Value,
            pet.Title,
            pet.OwnerId.Value,
            pet.MicrochipId,
            pet.Description,
            pet.Name,
            pet.Species,
            pet.AgeYears,
            pet.IsVaccinated,
            pet.Attributes,
            pet.CreatedAt,
            pet.UpdatedAt);
}

public record AppointmentVeterinarianDto(
    Guid Id,
    string FullName,
    string Phone,
    string? Email,
    string? Address,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static AppointmentVeterinarianDto FromDomainModel(
        Veterinarian veterinarian)
        => new(
            veterinarian.Id.Value,
            veterinarian.FullName,
            veterinarian.Phone,
            veterinarian.Email,
            veterinarian.Address,
            veterinarian.Notes,
            veterinarian.CreatedAt,
            veterinarian.UpdatedAt);
}

public record AppointmentDto(
    Guid Id,
    AppointmentPetDto Pet,
    AppointmentVeterinarianDto Veterinarian,
    DateTime ScheduledAt,
    int DurationMinutes,
    AppointmentStatus Status,
    string Reason,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static AppointmentDto FromDomainModel(Appointment appointment)
    {
        var pet = appointment.Pet
            ?? throw new InvalidOperationException(
                $"Pet for appointment {appointment.Id} was not loaded.");
        var veterinarian = appointment.Veterinarian
            ?? throw new InvalidOperationException(
                $"Veterinarian for appointment {appointment.Id} was not loaded.");

        return new(
            appointment.Id.Value,
            AppointmentPetDto.FromDomainModel(pet),
            AppointmentVeterinarianDto.FromDomainModel(veterinarian),
            appointment.ScheduledAt,
            appointment.DurationMinutes,
            appointment.Status,
            appointment.Reason,
            appointment.Notes,
            appointment.CreatedAt,
            appointment.UpdatedAt);
    }
}

public record SearchAppointmentDto(
    Guid? PetId = null,
    Guid? VeterinarianId = null,
    AppointmentStatus? Status = null,
    DateTime? ScheduledAtFrom = null,
    DateTime? ScheduledAtTo = null,
    int? DurationMinutes = null,
    string? Reason = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null,
    DateTime? UpdatedAtFrom = null,
    DateTime? UpdatedAtTo = null);

public record CreateAppointmentDto(
    Guid PetId,
    Guid VeterinarianId,
    DateTime ScheduledAt,
    int DurationMinutes,
    string Reason,
    string? Notes = null);

public record UpdateAppointmentDto(
    Guid PetId,
    Guid VeterinarianId,
    DateTime ScheduledAt,
    int DurationMinutes,
    string Reason,
    string? Notes = null);

public record UpdateAppointmentStatusDto(AppointmentStatus Status);
