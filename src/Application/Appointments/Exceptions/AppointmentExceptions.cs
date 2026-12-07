using Domain.Appointments;
using Domain.Pets;
using Domain.Veterinarians;

namespace Application.Appointments.Exceptions;

public abstract class AppointmentException(
    AppointmentId appointmentId,
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    public AppointmentId AppointmentId { get; } = appointmentId;
}

public class AppointmentNotFoundException(AppointmentId appointmentId)
    : AppointmentException(
        appointmentId,
        $"Appointment not found under id {appointmentId}");

public class AppointmentPetNotFoundException(PetId petId)
    : AppointmentException(
        AppointmentId.Empty(),
        $"Pet not found under id {petId}");

public class AppointmentVeterinarianNotFoundException(VeterinarianId veterinarianId)
    : AppointmentException(
        AppointmentId.Empty(),
        $"Veterinarian not found under id {veterinarianId}");

public class AppointmentConflictException(
    VeterinarianId veterinarianId,
    DateTime scheduledAt)
    : AppointmentException(
        AppointmentId.Empty(),
        $"Veterinarian {veterinarianId} already has an appointment at {scheduledAt:O}.");

public class AppointmentForbiddenException()
    : AppointmentException(
        AppointmentId.Empty(),
        "You are not allowed to perform this appointment operation.");

public class AppointmentNotEditableException(
    AppointmentId appointmentId,
    AppointmentStatus status)
    : AppointmentException(
        appointmentId,
        $"Appointment {appointmentId} cannot be edited in status {status}.");

public class AppointmentInvalidStatusTransitionException(
    AppointmentId appointmentId,
    AppointmentStatus currentStatus,
    AppointmentStatus requestedStatus)
    : AppointmentException(
        appointmentId,
        $"Cannot change appointment {appointmentId} status from {currentStatus} to {requestedStatus}.");

public class AppointmentUnhandledException(
    AppointmentId appointmentId,
    Exception? innerException = null)
    : AppointmentException(
        appointmentId,
        $"Unhandled exception under id {appointmentId}",
        innerException);
