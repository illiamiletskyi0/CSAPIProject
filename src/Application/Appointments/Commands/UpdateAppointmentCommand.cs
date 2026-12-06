using Application.Appointments.Exceptions;
using Application.Common.Interfaces.Repositories;
using Domain.Appointments;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Appointments.Commands;

public record UpdateAppointmentCommand
    : IRequest<Either<AppointmentException, Appointment>>
{
    public required Guid Id { get; init; }
    public required PetId PetId { get; init; }
    public required VeterinarianId VeterinarianId { get; init; }
    public required DateTime ScheduledAt { get; init; }
    public required int DurationMinutes { get; init; }
    public required string Reason { get; init; }
    public string? Notes { get; init; }
}

public class UpdateAppointmentCommandHandler(
    IAppointmentRepository appointmentRepository,
    IPetRepository petRepository,
    IVeterinarianRepository veterinarianRepository)
    : IRequestHandler<UpdateAppointmentCommand, Either<AppointmentException, Appointment>>
{
    public async Task<Either<AppointmentException, Appointment>> Handle(
        UpdateAppointmentCommand request,
        CancellationToken cancellationToken)
    {
        var appointmentId = new AppointmentId(request.Id);
        var appointment = await appointmentRepository.GetById(
            appointmentId,
            cancellationToken);

        if (appointment.IsNone)
        {
            return new AppointmentNotFoundException(appointmentId);
        }

        var entity = appointment.Match(x => x, () => null!);

        if (entity.Status != AppointmentStatus.Scheduled)
        {
            return new AppointmentNotEditableException(entity.Id, entity.Status);
        }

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
            entity.UpdateDetails(
                request.PetId,
                request.VeterinarianId,
                request.ScheduledAt,
                request.DurationMinutes,
                request.Reason,
                request.Notes);

            var hasConflict = await appointmentRepository.HasConflict(
                entity.VeterinarianId,
                entity.ScheduledAt,
                entity.EndsAt,
                entity.Id,
                cancellationToken);

            if (hasConflict)
            {
                return new AppointmentConflictException(
                    entity.VeterinarianId,
                    entity.ScheduledAt);
            }

            return await appointmentRepository.Update(entity, cancellationToken);
        }
        catch (Exception exception)
        {
            return new AppointmentUnhandledException(entity.Id, exception);
        }
    }
}
