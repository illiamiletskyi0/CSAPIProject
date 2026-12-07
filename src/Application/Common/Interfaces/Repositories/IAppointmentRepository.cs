using Domain.Appointments;
using Domain.Veterinarians;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IAppointmentRepository
{
    Task<Option<Appointment>> GetById(
        AppointmentId id,
        CancellationToken cancellationToken);

    Task<Appointment> Add(
        Appointment appointment,
        CancellationToken cancellationToken);

    Task<Appointment> Update(
        Appointment appointment,
        CancellationToken cancellationToken);

    Task Delete(
        Appointment appointment,
        CancellationToken cancellationToken);

    Task<bool> HasConflict(
        VeterinarianId veterinarianId,
        DateTime start,
        DateTime end,
        AppointmentId? excludedAppointmentId,
        CancellationToken cancellationToken);
}
