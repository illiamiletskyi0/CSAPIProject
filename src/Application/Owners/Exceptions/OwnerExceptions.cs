using Domain.Owners;

namespace Application.Owners.Exceptions;

public abstract class OwnerException(OwnerId ownerId, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public OwnerId OwnerId { get; } = ownerId;
}

public class OwnerNotFoundException(OwnerId ownerId)
    : OwnerException(ownerId, $"Owner not found under id {ownerId}");

public class OwnerHasPetsException(OwnerId ownerId)
    : OwnerException(ownerId, $"Owner {ownerId} cannot be deleted because they have pets.");

public class OwnerUnhandledException(OwnerId ownerId, Exception? innerException = null)
    : OwnerException(ownerId, $"Unhandled exception under id {ownerId}", innerException);
