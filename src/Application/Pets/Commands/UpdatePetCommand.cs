using Application.Common.Interfaces.Repositories;
using Application.Pets.Exceptions;
using Domain.Pets;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Pets.Commands;

public record UpdatePetCommand : IRequest<Either<PetException, Pet>>
{
    public required Guid Id { get; init; }
    public required string MicrochipId { get; init; }
    public required string Description { get; init; }
    public required string Name { get; init; }
    public required Species Species { get; init; }
    public required int AgeYears { get; init; }
    public required bool IsVaccinated { get; init; }
    public PetAttributes Attributes { get; init; } = PetAttributes.Empty();
}

public class UpdatePetCommandHandler(IPetRepository petRepository)
    : IRequestHandler<UpdatePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        UpdatePetCommand request,
        CancellationToken cancellationToken)
    {
        var petId = new PetId(request.Id);
        var pet = await petRepository.GetById(petId, cancellationToken);

        return await pet.MatchAsync(
            p => CheckDuplicates(p.Id, request.MicrochipId, cancellationToken)
                .BindAsync(_ => UpdateEntity(p, request, cancellationToken)),
            () => new PetNotFoundException(petId));
    }

    private async Task<Either<PetException, Unit>> CheckDuplicates(
        PetId currentPetId,
        string microchipId,
        CancellationToken cancellationToken)
    {
        var pet = await petRepository.GetByMicrochipId(microchipId, cancellationToken);

        return pet.Match<Either<PetException, Unit>>(
            p => p.Id == currentPetId ? Unit.Default : new PetAlreadyExistsException(p.Id),
            () => Unit.Default);
    }

    private async Task<Either<PetException, Pet>> UpdateEntity(
        Pet pet,
        UpdatePetCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            pet.UpdateDetails(
                request.MicrochipId,
                request.Description,
                request.Name,
                request.Species,
                request.AgeYears,
                request.IsVaccinated,
                request.Attributes);

            return await petRepository.Update(pet, cancellationToken);
        }
        catch (Exception exception)
        {
            return new PetUnhandledException(pet.Id, exception);
        }
    }
}
