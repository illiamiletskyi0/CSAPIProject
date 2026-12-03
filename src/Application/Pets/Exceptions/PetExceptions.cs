using Domain.Owners;
using Domain.Pets;

namespace Application.Pets.Exceptions;

public abstract class PetException(PetId petId, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public PetId PetId { get; } = petId;
}

public class PetAlreadyExistsException(PetId petId, string? message = null)
    : PetException(petId, message ?? $"Pet already exists under id {petId}");

public class PetNotFoundException(PetId petId)
    : PetException(petId, $"Pet not found under id {petId}");

public class PetOwnerNotFoundException(OwnerId ownerId)
    : PetException(PetId.Empty(), $"Owner not found under id {ownerId}");

public class PetUnhandledException(PetId petId, Exception? innerException = null)
    : PetException(petId, $"Unhandled exception under id {petId}", innerException);
