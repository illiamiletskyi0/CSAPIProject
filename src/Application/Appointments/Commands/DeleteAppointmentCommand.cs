using Application.Appointments.Exceptions;
using Application.Common.Interfaces.Repositories;
using Domain.Appointments;
using LanguageExt;
using MediatR;

namespace Application.Appointments.Commands;

public record DeleteAppointmentCommand
    : IRequest<Either<AppointmentException, Appointment>>
{
    public required Guid Id { get; init; }
}

public class DeleteAppointmentCommandHandler(
    IAppointmentRepository appointmentRepository)
    : IRequestHandler<DeleteAppointmentCommand, Either<AppointmentException, Appointment>>
{
    public async Task<Either<AppointmentException, Appointment>> Handle(
        DeleteAppointmentCommand request,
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

        try
        {
            await appointmentRepository.Delete(entity, cancellationToken);
            return entity;
        }
        catch (Exception exception)
        {
            return new AppointmentUnhandledException(entity.Id, exception);
        }
    }
}
