using Application.Attachments.Exceptions;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Storage;
using Domain.Attachments;
using LanguageExt;
using MediatR;

namespace Application.Attachments.Commands;

public record DeleteAttachmentCommand : IRequest<Either<AttachmentException, Attachment>>
{
    public required Guid Id { get; init; }
}

public class DeleteAttachmentCommandHandler(
    IAttachmentRepository attachmentRepository,
    IFileStorage fileStorage)
    : IRequestHandler<DeleteAttachmentCommand, Either<AttachmentException, Attachment>>
{
    public async Task<Either<AttachmentException, Attachment>> Handle(
        DeleteAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        var attachmentId = new AttachmentId(request.Id);
        var attachment = await attachmentRepository.GetById(attachmentId, cancellationToken);

        return await attachment.MatchAsync(
            existing => DeleteEntity(existing, cancellationToken),
            () => new AttachmentNotFoundException(attachmentId));
    }

    private async Task<Either<AttachmentException, Attachment>> DeleteEntity(
        Attachment attachment,
        CancellationToken cancellationToken)
    {
        try
        {
            await attachmentRepository.Delete(attachment, cancellationToken);
        }
        catch (Exception exception)
        {
            return new AttachmentUnhandledException(attachment.Id, exception);
        }

        try
        {
            await fileStorage.DeleteAsync(attachment.StoragePath, cancellationToken);
        }
        catch
        {
            // The database record is already removed; orphan cleanup is best-effort.
        }

        return attachment;
    }
}
