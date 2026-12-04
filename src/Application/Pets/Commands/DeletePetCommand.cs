using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Storage;
using Application.Pets.Exceptions;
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
    IAttachmentQueries attachmentQueries,
    IFileStorage fileStorage)
    : IRequestHandler<DeletePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        DeletePetCommand request,
        CancellationToken cancellationToken)
    {
        var petId = new PetId(request.Id);
        var pet = await petRepository.GetById(petId, cancellationToken);

        return await pet.MatchAsync(
            p => DeleteEntity(p, cancellationToken),
            () => new PetNotFoundException(petId));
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
}
