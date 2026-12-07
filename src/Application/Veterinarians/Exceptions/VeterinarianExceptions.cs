using Domain.Veterinarians;

namespace Application.Veterinarians.Exceptions;

public abstract class VeterinarianException(
    VeterinarianId veterinarianId,
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    public VeterinarianId VeterinarianId { get; } = veterinarianId;
}

public class VeterinarianNotFoundException(VeterinarianId veterinarianId)
    : VeterinarianException(
        veterinarianId,
        $"Veterinarian not found under id {veterinarianId}");

public class VeterinarianEmailNotFoundException(string email)
    : VeterinarianException(
        VeterinarianId.Empty(),
        $"Veterinarian with email '{email}' was not found.");

public class VeterinarianProfileNotFoundException()
    : VeterinarianException(
        VeterinarianId.Empty(),
        "Veterinarian profile was not found for the current user.");

public class VeterinarianAlreadyExistsException(
    VeterinarianId veterinarianId,
    string? message = null)
    : VeterinarianException(
        veterinarianId,
        message ?? $"Veterinarian already exists under id {veterinarianId}.");

public class VeterinarianAlreadyLinkedException(VeterinarianId veterinarianId)
    : VeterinarianException(
        veterinarianId,
        $"Veterinarian {veterinarianId} is already linked to another user.");

public class VeterinarianEmailMissingException()
    : VeterinarianException(
        VeterinarianId.Empty(),
        "The authenticated user does not have an email address.");

public class VeterinarianHasMedicalRecordsException(VeterinarianId veterinarianId)
    : VeterinarianException(
        veterinarianId,
        $"Veterinarian {veterinarianId} cannot be deleted because medical records reference them.");

public class VeterinarianUnhandledException(
    VeterinarianId veterinarianId,
    Exception? innerException = null)
    : VeterinarianException(
        veterinarianId,
        $"Unhandled exception under id {veterinarianId}",
        innerException);
