using Domain.Appointments;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IAppointmentQueries
{
    Task<IReadOnlyList<Appointment>> GetAll(
        DateTime? from,
        DateTime? to,
        AppointmentStatus? status,
        VeterinarianId? veterinarianId,
        PetId? petId,
        OwnerId? ownerId,
        CancellationToken cancellationToken);

    Task<Option<Appointment>> GetById(
        AppointmentId id,
        CancellationToken cancellationToken);
}
