using Application.Common.Interfaces.Repositories;
using Application.Pets.Exceptions;
using Domain.Pets;
using LanguageExt;
using MediatR;

namespace Application.Pets.Commands;

public record CreatePetCommand : IRequest<Either<PetException, Pet>>
{
    public required string MicrochipId { get; init; }
    public required string Description { get; init; }
    public required string Name { get; init; }
    public required Species Species { get; init; }
    public required int AgeYears { get; init; }
    public required bool IsVaccinated { get; init; }
    public PetAttributes Attributes { get; init; } = PetAttributes.Empty();
}

public class CreatePetCommandHandler(IPetRepository petRepository)
    : IRequestHandler<CreatePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        CreatePetCommand request,
        CancellationToken cancellationToken)
    {
        var existingPet = await petRepository.GetByMicrochipId(request.MicrochipId,
            cancellationToken);

        return await existingPet.MatchAsync(
            p => new PetAlreadyExistsException(p.Id),
            () => CreateEntity(request, cancellationToken));
    }

    private async Task<Either<PetException, Pet>> CreateEntity(
        CreatePetCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var pet = Pet.New(
                PetId.New(),
                request.MicrochipId,
                request.Description,
                request.Name,
                request.Species,
                request.AgeYears,
                request.IsVaccinated,
                request.Attributes);
            return await petRepository.Add(pet, cancellationToken);
        }
        catch (Exception exception)
        {
            return new PetUnhandledException(PetId.Empty(), exception);
        }
    }
}
