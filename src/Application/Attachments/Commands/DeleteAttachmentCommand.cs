using Application.Attachments.Exceptions;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Storage;
using Domain.Attachments;
using Domain.Owners;
using Domain.Pets;
using LanguageExt;
using MediatR;

namespace Application.Attachments.Commands;

public record DeleteAttachmentCommand : IRequest<Either<AttachmentException, Attachment>>
{
    public required Guid Id { get; init; }
}

public class DeleteAttachmentCommandHandler(
    IAttachmentRepository attachmentRepository,
    IPetRepository petRepository,
    IOwnerRepository ownerRepository,
    IFileStorage fileStorage,
    ICurrentUser currentUser)
    : IRequestHandler<DeleteAttachmentCommand, Either<AttachmentException, Attachment>>
{
    public async Task<Either<AttachmentException, Attachment>> Handle(
        DeleteAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        var attachmentId = new AttachmentId(request.Id);
        var attachment = await attachmentRepository.GetById(attachmentId, cancellationToken);

        if (attachment.IsNone)
        {
            return new AttachmentNotFoundException(attachmentId);
        }

        var entity = attachment.Match(x => x, () => null!);

        if (!currentUser.IsStaff)
        {
            var pet = await petRepository.GetById(entity.PetId, cancellationToken);

            if (pet.IsNone ||
                !await IsOwnedByCurrentUser(
                    pet.Match(x => x, () => null!),
                    cancellationToken))
            {
                return new AttachmentPetNotFoundException(entity.PetId);
            }
        }

        return await DeleteEntity(entity, cancellationToken);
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

    private async Task<bool> IsOwnedByCurrentUser(
        Pet pet,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return false;
        }

        var owner = await ownerRepository.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);

        return owner.Match(
            x => x.Id == pet.OwnerId,
            () => false);
    }
}
