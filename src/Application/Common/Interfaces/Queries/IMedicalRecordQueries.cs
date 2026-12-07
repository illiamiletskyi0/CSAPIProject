using Domain.Appointments;
using Domain.MedicalRecords;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IMedicalRecordQueries
{
    Task<IReadOnlyList<MedicalRecord>> GetAll(
        PetId? petId,
        AppointmentId? appointmentId,
        VeterinarianId? veterinarianId,
        MedicalRecordType? type,
        string? title,
        DateTime? recordedAtFrom,
        DateTime? recordedAtTo,
        DateTime? nextDueAtFrom,
        DateTime? nextDueAtTo,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        DateTime? updatedAtFrom,
        DateTime? updatedAtTo,
        OwnerId? ownerId,
        CancellationToken cancellationToken);

    Task<Option<MedicalRecord>> GetById(
        MedicalRecordId id,
        CancellationToken cancellationToken);

    Task<bool> AnyForVeterinarian(
        VeterinarianId veterinarianId,
        CancellationToken cancellationToken);
}
