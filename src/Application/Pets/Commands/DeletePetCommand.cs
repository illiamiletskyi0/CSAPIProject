using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Storage;
using Application.Pets.Exceptions;
using Domain.Owners;
using Domain.Pets;
using LanguageExt;
using MediatR;

namespace Application.Pets.Commands;

public record DeletePetCommand : IRequest<Either<PetException, Pet>>
{
    public required Guid Id { get; init; }
}

public class DeletePetCommandHandler(
    IPetRepository petRepository,
    IOwnerRepository ownerRepository,
    IAttachmentQueries attachmentQueries,
    IFileStorage fileStorage,
    ICurrentUser currentUser)
    : IRequestHandler<DeletePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        DeletePetCommand request,
        CancellationToken cancellationToken)
    {
        var petId = new PetId(request.Id);
        var pet = await petRepository.GetById(petId, cancellationToken);

        if (pet.IsNone)
        {
            return new PetNotFoundException(petId);
        }

        var entity = pet.Match(x => x, () => null!);

        if (!currentUser.IsStaff && !await IsOwnedByCurrentUser(entity, cancellationToken))
        {
            return new PetNotFoundException(petId);
        }

        return await DeleteEntity(entity, cancellationToken);
    }

    private async Task<Either<PetException, Pet>> DeleteEntity(
        Pet pet,
        CancellationToken cancellationToken)
    {
        var attachments = await attachmentQueries.GetByPetId(pet.Id, cancellationToken);
        var attachmentList = attachments.Match(list => list, () => []);

        try
        {
            await petRepository.Delete(pet, cancellationToken);
        }
        catch (Exception exception)
        {
            return new PetUnhandledException(pet.Id, exception);
        }

        foreach (var attachment in attachmentList)
        {
            try
            {
                await fileStorage.DeleteAsync(attachment.StoragePath, cancellationToken);
            }
            catch
            {
                // The Pet and attachment rows are already removed; file cleanup is best-effort.
            }
        }

        return pet;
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
