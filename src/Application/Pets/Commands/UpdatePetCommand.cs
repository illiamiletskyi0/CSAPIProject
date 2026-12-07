using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Application.Pets.Exceptions;
using Domain.Owners;
using Domain.PetCategories;
using Domain.Pets;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Pets.Commands;

public record UpdatePetCommand : IRequest<Either<PetException, Pet>>
{
    public required Guid Id { get; init; }
    public required OwnerId OwnerId { get; init; }
    public required IReadOnlyCollection<Guid> CategoryIds { get; init; }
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
    IOwnerRepository ownerRepository,
    IPetCategoryRepository categoryRepository,
    ICurrentUser currentUser,
    ITransactionManager transactionManager)
    : IRequestHandler<UpdatePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        UpdatePetCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction =
                await transactionManager.BeginTransactionAsync(cancellationToken);

            var result = await HandleCore(request, cancellationToken);

            if (result.IsRight)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return result;
        }
        catch (Exception exception)
        {
            return new PetUnhandledException(new PetId(request.Id), exception);
        }
    }

    private async Task<Either<PetException, Pet>> HandleCore(
        UpdatePetCommand request,
        CancellationToken cancellationToken)
    {
        var petId = new PetId(request.Id);
        var pet = await petRepository.GetById(petId, cancellationToken);

        if (pet.IsNone)
        {
            return new PetNotFoundException(petId);
        }

        var entity = pet.Match(x => x, () => null!);
        var ownerId = request.OwnerId;

        if (!currentUser.IsStaff)
        {
            var currentOwner = await GetCurrentOwnerAsync(cancellationToken);

            if (currentOwner.IsNone)
            {
                return new PetNotFoundException(petId);
            }

            var owner = currentOwner.Match(x => x, () => null!);

            if (entity.OwnerId != owner.Id)
            {
                return new PetNotFoundException(petId);
            }

            ownerId = owner.Id;
        }

        var normalizedRequest = request with { OwnerId = ownerId };

        return await UpdateWithOwnerCheck(
            entity,
            normalizedRequest,
            cancellationToken);
    }

    private async Task<Either<PetException, Pet>> UpdateWithOwnerCheck(
        Pet pet,
        UpdatePetCommand request,
        CancellationToken cancellationToken)
    {
        var owner = await ownerRepository.GetById(request.OwnerId, cancellationToken);

        return await owner.MatchAsync(
            o => UpdateWithCategories(pet, request, o, cancellationToken),
            () => new PetOwnerNotFoundException(request.OwnerId));
    }

    private async Task<Either<PetException, Pet>> UpdateWithCategories(
        Pet pet,
        UpdatePetCommand request,
        Owner owner,
        CancellationToken cancellationToken)
    {
        var (categories, missingIds) = await ResolveCategories(
            request.CategoryIds,
            cancellationToken);

        if (missingIds.Count > 0)
        {
            return new PetCategoriesNotFoundException(missingIds);
        }

        return await CheckDuplicates(
                pet,
                request.Title,
                request.MicrochipId,
                cancellationToken)
            .BindAsync(_ => UpdateEntity(
                pet,
                request,
                owner,
                categories,
                ResolveTitle(pet, request.Title),
                cancellationToken));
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
        IReadOnlyList<PetCategory> categories,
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

            pet.SyncCategories(categories);

            return await petRepository.Update(pet, cancellationToken);
        }
        catch (Exception exception)
        {
            return new PetUnhandledException(pet.Id, exception);
        }
    }

    private async Task<(
        IReadOnlyList<PetCategory> Categories,
        IReadOnlyCollection<PetCategoryId> MissingIds)> ResolveCategories(
        IReadOnlyCollection<Guid> categoryIds,
        CancellationToken cancellationToken)
    {
        var requestedIds = categoryIds
            .Select(id => new PetCategoryId(id))
            .Distinct()
            .ToList();

        if (requestedIds.Count == 0)
        {
            return ([], []);
        }

        var categories = await categoryRepository.GetByIds(requestedIds, cancellationToken);
        var foundIds = categories.Select(x => x.Id).ToHashSet();
        var missingIds = requestedIds
            .Where(id => !foundIds.Contains(id))
            .ToList();

        return (categories, missingIds);
    }

    private static string ResolveTitle(Pet pet, string? requestedTitle)
        => string.IsNullOrWhiteSpace(requestedTitle)
            ? pet.Title
            : requestedTitle.Trim();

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
