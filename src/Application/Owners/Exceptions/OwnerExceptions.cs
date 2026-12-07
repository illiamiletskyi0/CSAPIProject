using Domain.Owners;

namespace Application.Owners.Exceptions;

public abstract class OwnerException(OwnerId ownerId, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public OwnerId OwnerId { get; } = ownerId;
}

public class OwnerNotFoundException(OwnerId ownerId)
    : OwnerException(ownerId, $"Owner not found under id {ownerId}");

public class OwnerEmailNotFoundException(string email)
    : OwnerException(OwnerId.Empty(), $"Owner with email '{email}' was not found.");

public class OwnerProfileNotFoundException()
    : OwnerException(
        OwnerId.Empty(),
        "Owner profile was not found for the current user.");

public class OwnerAlreadyExistsException(OwnerId ownerId, string? message = null)
    : OwnerException(
        ownerId,
        message ?? $"Owner already exists under id {ownerId}.");

public class OwnerAlreadyLinkedException(OwnerId ownerId)
    : OwnerException(
        ownerId,
        $"Owner {ownerId} is already linked to another user.");

public class OwnerEmailMissingException()
    : OwnerException(
        OwnerId.Empty(),
        "The authenticated user does not have an email address.");

public class OwnerHasPetsException(OwnerId ownerId)
    : OwnerException(ownerId, $"Owner {ownerId} cannot be deleted because they have pets.");

public class OwnerUnhandledException(OwnerId ownerId, Exception? innerException = null)
    : OwnerException(ownerId, $"Unhandled exception under id {ownerId}", innerException);
