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
    public string? Title { get; init; }
    public required string MicrochipId { get; init; }
    public required string Description { get; init; }
    public required string Name { get; init; }
    public required Species Species { get; init; }
    public required int AgeYears { get; init; }
    public required bool IsVaccinated { get; init; }
    public PetAttributes Attributes { get; init; } = PetAttributes.Empty();
}

public class CreatePetCommandHandler(
    IPetRepository petRepository,
    IOwnerRepository ownerRepository,
    IPetCategoryRepository categoryRepository,
    INotificationQueue notificationQueue)
    : IRequestHandler<CreatePetCommand, Either<PetException, Pet>>
{
    public async Task<Either<PetException, Pet>> Handle(
        CreatePetCommand request,
        CancellationToken cancellationToken)
    {
        var owner = await ownerRepository.GetById(request.OwnerId, cancellationToken);

        return await owner.MatchAsync(
            _ => CreateWithCategories(request, cancellationToken),
            () => new PetOwnerNotFoundException(request.OwnerId));
    }

    private async Task<Either<PetException, Pet>> CreateWithCategories(
        CreatePetCommand request,
        CancellationToken cancellationToken)
    {
        var (categories, missingIds) = await ResolveCategories(request.CategoryIds, cancellationToken);

        if (missingIds.Count > 0)
        {
            return new PetCategoriesNotFoundException(missingIds);
        }

        return await CreateWithUniqueTitle(request, categories, cancellationToken);
    }

    private async Task<Either<PetException, Pet>> CreateWithUniqueTitle(
        CreatePetCommand request,
        IReadOnlyList<PetCategory> categories,
        CancellationToken cancellationToken)
    {
        var title = string.IsNullOrWhiteSpace(request.Title)
            ? GenerateTitle()
            : request.Title.Trim();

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
                request.IsVaccinated,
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

    private static string GenerateTitle()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd-HH-mm-ss-fff");
        var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();

        return $"PET-{timestamp}-{suffix}";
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
}
