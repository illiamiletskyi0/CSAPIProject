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

        return await pet.MatchAsync(
            entity => DeleteIfAllowed(entity, cancellationToken),
            () => new PetNotFoundException(petId));
    }

    private async Task<Either<PetException, Pet>> DeleteIfAllowed(
        Pet pet,
        CancellationToken cancellationToken)
    {
        if (currentUser.IsStaff)
        {
            return await DeleteEntity(pet, cancellationToken);
        }

        var currentOwner = await GetCurrentOwnerAsync(cancellationToken);

        return await currentOwner.MatchAsync(
            owner => owner.Id == pet.OwnerId
                ? DeleteEntity(pet, cancellationToken)
                : Task.FromResult<Either<PetException, Pet>>(
                    new PetNotFoundException(pet.Id)),
            () => new PetNotFoundException(pet.Id));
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

    private async Task<Option<Owner>> GetCurrentOwnerAsync(
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return Option<Owner>.None;
        }

        return await ownerRepository.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);
    }
}
