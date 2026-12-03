using Application.Common.Interfaces.Repositories;
using Application.Pets.Exceptions;
using Domain.Pets;
using LanguageExt;
using MediatR;

namespace Application.Pets.Commands;

public record DeletePetCommand : IRequest<Either<PetException, Pet>>
{
    public required Guid Id { get; init; }
}

public class DeletePetCommandHandler(IPetRepository petRepository)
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
        try
        {
            await petRepository.Delete(pet, cancellationToken);
            return pet;
        }
        catch (Exception exception)
        {
            return new PetUnhandledException(pet.Id, exception);
        }
    }
}
