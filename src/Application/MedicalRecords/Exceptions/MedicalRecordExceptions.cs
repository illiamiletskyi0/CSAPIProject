using Domain.Appointments;
using Domain.MedicalRecords;
using Domain.Pets;
using Domain.Veterinarians;

namespace Application.MedicalRecords.Exceptions;

public abstract class MedicalRecordException(
    MedicalRecordId medicalRecordId,
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    public MedicalRecordId MedicalRecordId { get; } = medicalRecordId;
}

public class MedicalRecordNotFoundException(MedicalRecordId medicalRecordId)
    : MedicalRecordException(
        medicalRecordId,
        $"Medical record not found under id {medicalRecordId}");

public class MedicalRecordPetNotFoundException(PetId petId)
    : MedicalRecordException(
        MedicalRecordId.Empty(),
        $"Pet not found under id {petId}");

public class MedicalRecordVeterinarianNotFoundException(VeterinarianId veterinarianId)
    : MedicalRecordException(
        MedicalRecordId.Empty(),
        $"Veterinarian not found under id {veterinarianId}");

public class MedicalRecordAppointmentNotFoundException(AppointmentId appointmentId)
    : MedicalRecordException(
        MedicalRecordId.Empty(),
        $"Appointment not found under id {appointmentId}");

public class MedicalRecordVeterinarianRequiredException()
    : MedicalRecordException(
        MedicalRecordId.Empty(),
        "Veterinarian id is required.");

public class MedicalRecordAppointmentPetMismatchException(
    AppointmentId appointmentId,
    PetId petId)
    : MedicalRecordException(
        MedicalRecordId.Empty(),
        $"Appointment {appointmentId} does not belong to pet {petId}.");

public class MedicalRecordForbiddenException()
    : MedicalRecordException(
        MedicalRecordId.Empty(),
        "You are not allowed to perform this medical record operation.");

public class MedicalRecordUnhandledException(
    MedicalRecordId medicalRecordId,
    Exception? innerException = null)
    : MedicalRecordException(
        medicalRecordId,
        $"Unhandled exception under id {medicalRecordId}",
        innerException);
