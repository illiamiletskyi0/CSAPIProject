using Domain.Appointments;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IAppointmentQueries
{
    Task<IReadOnlyList<Appointment>> GetAll(
        PetId? petId,
        VeterinarianId? veterinarianId,
        AppointmentStatus? status,
        DateTime? scheduledAtFrom,
        DateTime? scheduledAtTo,
        int? durationMinutes,
        string? reason,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        DateTime? updatedAtFrom,
        DateTime? updatedAtTo,
        OwnerId? ownerId,
        CancellationToken cancellationToken);

    Task<Option<Appointment>> GetById(
        AppointmentId id,
        CancellationToken cancellationToken);
}
