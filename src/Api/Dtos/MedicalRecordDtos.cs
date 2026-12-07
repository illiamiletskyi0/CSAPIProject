using Domain.MedicalRecords;

namespace Api.Dtos;

public record MedicalRecordListItemDto(
    Guid Id,
    Guid PetId,
    Guid? AppointmentId,
    Guid VeterinarianId,
    MedicalRecordType Type,
    string Title,
    string Description,
    DateTime RecordedAt,
    DateTime? NextDueAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static MedicalRecordListItemDto FromDomainModel(
        MedicalRecord medicalRecord)
        => new(
            medicalRecord.Id.Value,
            medicalRecord.PetId.Value,
            medicalRecord.AppointmentId?.Value,
            medicalRecord.VeterinarianId.Value,
            medicalRecord.Type,
            medicalRecord.Title,
            medicalRecord.Description,
            medicalRecord.RecordedAt,
            medicalRecord.NextDueAt,
            medicalRecord.CreatedAt,
            medicalRecord.UpdatedAt);
}

public record MedicalRecordDto(
    Guid Id,
    PetSummaryDto Pet,
    VeterinarianDto Veterinarian,
    Guid? AppointmentId,
    MedicalRecordType Type,
    string Title,
    string Description,
    DateTime RecordedAt,
    DateTime? NextDueAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static MedicalRecordDto FromDomainModel(MedicalRecord medicalRecord)
    {
        var pet = medicalRecord.Pet
            ?? throw new InvalidOperationException(
                $"Pet for medical record {medicalRecord.Id} was not loaded.");
        var veterinarian = medicalRecord.Veterinarian
            ?? throw new InvalidOperationException(
                $"Veterinarian for medical record {medicalRecord.Id} was not loaded.");

        return new(
            medicalRecord.Id.Value,
            PetSummaryDto.FromDomainModel(pet),
            VeterinarianDto.FromDomainModel(veterinarian),
            medicalRecord.AppointmentId?.Value,
            medicalRecord.Type,
            medicalRecord.Title,
            medicalRecord.Description,
            medicalRecord.RecordedAt,
            medicalRecord.NextDueAt,
            medicalRecord.CreatedAt,
            medicalRecord.UpdatedAt);
    }
}

public record SearchMedicalRecordDto(
    Guid? PetId = null,
    Guid? AppointmentId = null,
    Guid? VeterinarianId = null,
    MedicalRecordType? Type = null,
    string? Title = null,
    DateTime? RecordedAtFrom = null,
    DateTime? RecordedAtTo = null,
    DateTime? NextDueAtFrom = null,
    DateTime? NextDueAtTo = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null,
    DateTime? UpdatedAtFrom = null,
    DateTime? UpdatedAtTo = null);

public record CreateMedicalRecordDto(
    Guid? VeterinarianId,
    Guid? AppointmentId,
    MedicalRecordType Type,
    string Title,
    string Description,
    DateTime RecordedAt,
    DateTime? NextDueAt = null);

public record UpdateMedicalRecordDto(
    MedicalRecordType Type,
    string Title,
    string Description,
    DateTime RecordedAt,
    DateTime? NextDueAt = null);
