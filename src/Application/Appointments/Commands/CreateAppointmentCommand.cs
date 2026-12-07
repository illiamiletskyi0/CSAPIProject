using Application.Appointments.Exceptions;
using Application.Common.Interfaces.Repositories;
using Domain.Appointments;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Appointments.Commands;

public record CreateAppointmentCommand
    : IRequest<Either<AppointmentException, Appointment>>
{
    public required PetId PetId { get; init; }
    public required VeterinarianId VeterinarianId { get; init; }
    public required DateTime ScheduledAt { get; init; }
    public required int DurationMinutes { get; init; }
    public required string Reason { get; init; }
    public string? Notes { get; init; }
}

public class CreateAppointmentCommandHandler(
    IAppointmentRepository appointmentRepository,
    IPetRepository petRepository,
    IVeterinarianRepository veterinarianRepository)
    : IRequestHandler<CreateAppointmentCommand, Either<AppointmentException, Appointment>>
{
    public async Task<Either<AppointmentException, Appointment>> Handle(
        CreateAppointmentCommand request,
        CancellationToken cancellationToken)
    {
        var pet = await petRepository.GetById(request.PetId, cancellationToken);

        if (pet.IsNone)
        {
            return new AppointmentPetNotFoundException(request.PetId);
        }

        var veterinarian = await veterinarianRepository.GetById(
            request.VeterinarianId,
            cancellationToken);

        if (veterinarian.IsNone)
        {
            return new AppointmentVeterinarianNotFoundException(
                request.VeterinarianId);
        }

        try
        {
            var appointment = Appointment.New(
                AppointmentId.New(),
                request.PetId,
                request.VeterinarianId,
                request.ScheduledAt,
                request.DurationMinutes,
                request.Reason,
                request.Notes);

            var hasConflict = await appointmentRepository.HasConflict(
                appointment.VeterinarianId,
                appointment.ScheduledAt,
                appointment.EndsAt,
                excludedAppointmentId: null,
                cancellationToken);

            if (hasConflict)
            {
                return new AppointmentConflictException(
                    appointment.VeterinarianId,
                    appointment.ScheduledAt);
            }

            return await appointmentRepository.Add(appointment, cancellationToken);
        }
        catch (Exception exception)
        {
            return new AppointmentUnhandledException(
                AppointmentId.Empty(),
                exception);
        }
    }
}
