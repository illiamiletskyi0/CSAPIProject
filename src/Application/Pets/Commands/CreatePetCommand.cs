using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Notifications;
using Application.Common.Interfaces.Repositories;
using Application.Notifications;
using Application.Pets.Exceptions;
using Domain.Owners;
using Domain.PetCategories;
using Domain.Pets;
using LanguageExt;
using MediatR;

namespace Application.Pets.Commands;

public record CreatePetCommand : IRequest<Either<PetException, Pet>>
{
    public required OwnerId OwnerId { get; init; }
    public required IReadOnlyCollection<Guid> CategoryIds { get; init; }
    public required string Title { get; init; }
    public required string MicrochipId { get; init; }
    public required string Description { get; init; }
    public required string Name { get; init; }
    public required Species Species { get; init; }
    public required int AgeYears { get; init; }
    public PetAttributes Attributes { get; init; } = PetAttributes.Empty();
}

public class CreatePetCommandHandler(
    IPetRepository petRepository,
    IOwnerRepository ownerRepository,
    IPetCategoryRepository categoryRepository,
    INotificationQueue notificationQueue,
    ICurrentUser currentUser)
    : IRequestHandler<CreatePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        CreatePetCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUser.IsStaff)
        {
            return await CreateForOwner(request, request.OwnerId, cancellationToken);
        }

        var currentOwner = await GetCurrentOwnerAsync(cancellationToken);

        return await currentOwner.MatchAsync(
            owner => CreateForOwner(request, owner.Id, cancellationToken),
            () => new PetOwnerProfileNotFoundException());
    }

    private async Task<Either<PetException, Pet>> CreateForOwner(
        CreatePetCommand request,
        OwnerId ownerId,
        CancellationToken cancellationToken)
    {
        var owner = await ownerRepository.GetById(ownerId, cancellationToken);
        var normalizedRequest = request with { OwnerId = ownerId };

        return await owner.MatchAsync(
            _ => CreateWithCategories(normalizedRequest, cancellationToken),
            () => new PetOwnerNotFoundException(ownerId));
    }

    private async Task<Either<PetException, Pet>> CreateWithCategories(
        CreatePetCommand request,
        CancellationToken cancellationToken)
    {
        var categories = ResolveCategories(request.CategoryIds, cancellationToken);

        return await categories.BindAsync(resolvedCategories =>
            CreateWithUniqueTitle(request, resolvedCategories, cancellationToken));
    }

    private async Task<Either<PetException, Pet>> CreateWithUniqueTitle(
        CreatePetCommand request,
        IReadOnlyList<PetCategory> categories,
        CancellationToken cancellationToken)
    {
        var title = request.Title.Trim();
        var existingByTitle = await petRepository.GetByTitle(title, cancellationToken);

        return await existingByTitle.MatchAsync(
            p => new PetAlreadyExistsException(
                p.Id,
                $"Pet with title '{title}' already exists."),
            async () =>
            {
                var existingByMicrochip = await petRepository.GetByMicrochipId(
                    request.MicrochipId,
                    cancellationToken);

                return await existingByMicrochip.MatchAsync(
                    p => new PetAlreadyExistsException(
                        p.Id,
                        $"Pet with microchip '{request.MicrochipId}' already exists."),
                    () => CreateEntity(request, title, categories, cancellationToken));
            });
    }

    private async Task<Either<PetException, Pet>> CreateEntity(
        CreatePetCommand request,
        string title,
        IReadOnlyList<PetCategory> categories,
        CancellationToken cancellationToken)
    {
        Pet createdPet;

        try
        {
            var pet = Pet.New(
                PetId.New(),
                title,
                request.OwnerId,
                request.MicrochipId,
                request.Description,
                request.Name,
                request.Species,
                request.AgeYears,
                request.Attributes);

            pet.SyncCategories(categories);

            createdPet = await petRepository.Add(pet, cancellationToken);
        }
        catch (Exception exception)
        {
            return new PetUnhandledException(PetId.Empty(), exception);
        }

        notificationQueue.TryEnqueue(
            new PetCreatedNotification(
                createdPet.Id.Value,
                createdPet.OwnerId.Value,
                createdPet.Owner?.Email,
                createdPet.Owner?.FullName,
                createdPet.Title,
                createdPet.Name,
                createdPet.CreatedAt));

        return createdPet;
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

    private async Task<Either<PetException, IReadOnlyList<PetCategory>>> ResolveCategories(
        IReadOnlyCollection<Guid> categoryIds,
        CancellationToken cancellationToken)
    {
        var requestedIds = categoryIds
            .Select(id => new PetCategoryId(id))
            .Distinct()
            .ToList();

        if (requestedIds.Count == 0)
        {
            return Either<PetException, IReadOnlyList<PetCategory>>.Right(
                Array.Empty<PetCategory>());
        }

        var categories = await categoryRepository.GetByIds(requestedIds, cancellationToken);
        var foundIds = categories.Select(x => x.Id).ToHashSet();
        var missingIds = requestedIds
            .Where(id => !foundIds.Contains(id))
            .ToList();

        if (missingIds.Count > 0)
        {
            return Either<PetException, IReadOnlyList<PetCategory>>.Left(
                new PetCategoriesNotFoundException(missingIds));
        }

        return Either<PetException, IReadOnlyList<PetCategory>>.Right(categories);
    }
}
