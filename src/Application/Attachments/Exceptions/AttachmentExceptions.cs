using Domain.Attachments;
using Domain.Pets;

namespace Application.Attachments.Exceptions;

public abstract class AttachmentException(
    AttachmentId attachmentId,
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    public AttachmentId AttachmentId { get; } = attachmentId;
}

public class AttachmentNotFoundException(AttachmentId attachmentId)
    : AttachmentException(attachmentId, $"Attachment not found under id {attachmentId}");

public class AttachmentPetNotFoundException(PetId petId)
    : AttachmentException(AttachmentId.Empty(), $"Pet not found under id {petId}")
{
    public PetId PetId { get; } = petId;
}

public class AttachmentInvalidFileException(string message)
    : AttachmentException(AttachmentId.Empty(), message);

public class AttachmentStorageException(string message, Exception? innerException = null)
    : AttachmentException(AttachmentId.Empty(), message, innerException);

public class AttachmentUnhandledException(
    AttachmentId attachmentId,
    Exception? innerException = null)
    : AttachmentException(
        attachmentId,
        $"Unhandled exception under id {attachmentId}",
        innerException);
