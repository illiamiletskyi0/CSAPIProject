using Application.Appointments.Exceptions;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Domain.Appointments;
using LanguageExt;
using MediatR;

namespace Application.Appointments.Commands;

public record ChangeAppointmentStatusCommand
    : IRequest<Either<AppointmentException, Appointment>>
{
    public required Guid Id { get; init; }
    public required AppointmentStatus Status { get; init; }
}

public class ChangeAppointmentStatusCommandHandler(
    IAppointmentRepository appointmentRepository,
    IVeterinarianRepository veterinarianRepository,
    ICurrentUser currentUser)
    : IRequestHandler<ChangeAppointmentStatusCommand, Either<AppointmentException, Appointment>>
{
    public async Task<Either<AppointmentException, Appointment>> Handle(
        ChangeAppointmentStatusCommand request,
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

        if (!currentUser.IsManagementStaff && !currentUser.IsVeterinarian)
        {
            return new AppointmentForbiddenException();
        }

        if (currentUser.IsVeterinarian)
        {
            if (string.IsNullOrWhiteSpace(currentUser.UserId))
            {
                return new AppointmentForbiddenException();
            }

            var veterinarian = await veterinarianRepository.GetByExternalUserId(
                currentUser.UserId,
                cancellationToken);

            if (veterinarian.IsNone ||
                veterinarian.Match(x => x.Id, () => null!) != entity.VeterinarianId)
            {
                return new AppointmentForbiddenException();
            }

            if (request.Status is not (AppointmentStatus.Completed or AppointmentStatus.NoShow))
            {
                return new AppointmentForbiddenException();
            }
        }

        if (entity.Status == request.Status)
        {
            return entity;
        }

        if (entity.Status != AppointmentStatus.Scheduled)
        {
            return new AppointmentInvalidStatusTransitionException(
                entity.Id,
                entity.Status,
                request.Status);
        }

        try
        {
            entity.ChangeStatus(request.Status);
            return await appointmentRepository.Update(entity, cancellationToken);
        }
        catch (Exception exception)
        {
            return new AppointmentUnhandledException(entity.Id, exception);
        }
    }
}
