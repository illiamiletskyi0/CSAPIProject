using Application.Common.Interfaces.Repositories;
using Application.Pets.Exceptions;
using Domain.Owners;
using Domain.Pets;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Pets.Commands;

public record UpdatePetCommand : IRequest<Either<PetException, Pet>>
{
    public required Guid Id { get; init; }
    public required OwnerId OwnerId { get; init; }
    public string? Title { get; init; }
    public required string MicrochipId { get; init; }
    public required string Description { get; init; }
    public required string Name { get; init; }
    public required Species Species { get; init; }
    public required int AgeYears { get; init; }
    public required bool IsVaccinated { get; init; }
    public PetAttributes Attributes { get; init; } = PetAttributes.Empty();
}

public class UpdatePetCommandHandler(
    IPetRepository petRepository,
    IOwnerRepository ownerRepository)
    : IRequestHandler<UpdatePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        UpdatePetCommand request,
        CancellationToken cancellationToken)
    {
        var petId = new PetId(request.Id);
        var pet = await petRepository.GetById(petId, cancellationToken);

        return await pet.MatchAsync(
            p => UpdateWithOwnerCheck(p, request, cancellationToken),
            () => new PetNotFoundException(petId));
    }

    private async Task<Either<PetException, Pet>> UpdateWithOwnerCheck(
        Pet pet,
        UpdatePetCommand request,
        CancellationToken cancellationToken)
    {
        var owner = await ownerRepository.GetById(request.OwnerId, cancellationToken);

        return await owner.MatchAsync(
            o => CheckDuplicates(pet, request.Title, request.MicrochipId, cancellationToken)
                .BindAsync(_ => UpdateEntity(
                    pet,
                    request,
                    o,
                    ResolveTitle(pet, request.Title),
                    cancellationToken)),
            () => new PetOwnerNotFoundException(request.OwnerId));
    }

    private async Task<Either<PetException, Unit>> CheckDuplicates(
        Pet currentPet,
        string? requestedTitle,
        string microchipId,
        CancellationToken cancellationToken)
    {
        var title = ResolveTitle(currentPet, requestedTitle);
        var existingByTitle = await petRepository.GetByTitle(title, cancellationToken);

        return await existingByTitle.MatchAsync(
            p => p.Id == currentPet.Id
                ? CheckMicrochipDuplicate(currentPet, microchipId, cancellationToken)
                : Task.FromResult<Either<PetException, Unit>>(
                    new PetAlreadyExistsException(
                        p.Id,
                        $"Pet with title '{title}' already exists.")),
            () => CheckMicrochipDuplicate(currentPet, microchipId, cancellationToken));
    }

    private async Task<Either<PetException, Unit>> CheckMicrochipDuplicate(
        Pet currentPet,
        string microchipId,
        CancellationToken cancellationToken)
    {
        var existingByMicrochip = await petRepository.GetByMicrochipId(
            microchipId,
            cancellationToken);

        return existingByMicrochip.Match<Either<PetException, Unit>>(
            p => p.Id == currentPet.Id
                ? Unit.Default
                : new PetAlreadyExistsException(
                    p.Id,
                    $"Pet with microchip '{microchipId}' already exists."),
            () => Unit.Default);
    }

    private async Task<Either<PetException, Pet>> UpdateEntity(
        Pet pet,
        UpdatePetCommand request,
        Owner owner,
        string title,
        CancellationToken cancellationToken)
    {
        try
        {
            pet.UpdateDetails(
                title,
                owner,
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

    private static string ResolveTitle(Pet pet, string? requestedTitle)
        => string.IsNullOrWhiteSpace(requestedTitle)
            ? pet.Title
            : requestedTitle.Trim();
}
