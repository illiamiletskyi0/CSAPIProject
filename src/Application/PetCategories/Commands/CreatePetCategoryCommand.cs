using Application.Common.Interfaces.Repositories;
using Application.PetCategories.Exceptions;
using Domain.PetCategories;
using LanguageExt;
using MediatR;

namespace Application.PetCategories.Commands;

public record CreatePetCategoryCommand : IRequest<Either<PetCategoryException, PetCategory>>
{
    public required string Name { get; init; }
}

public class CreatePetCategoryCommandHandler(IPetCategoryRepository categoryRepository)
    : IRequestHandler<CreatePetCategoryCommand, Either<PetCategoryException, PetCategory>>
{
    public async Task<Either<PetCategoryException, PetCategory>> Handle(
        CreatePetCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var existing = await categoryRepository.GetByName(name, cancellationToken);

        return await existing.MatchAsync(
            category => new PetCategoryAlreadyExistsException(category.Id, name),
            () => CreateEntity(name, cancellationToken));
    }

    private async Task<Either<PetCategoryException, PetCategory>> CreateEntity(
        string name,
        CancellationToken cancellationToken)
    {
        try
        {
            var category = PetCategory.New(PetCategoryId.New(), name);
            return await categoryRepository.Add(category, cancellationToken);
        }
        catch (Exception exception)
        {
            return new PetCategoryUnhandledException(PetCategoryId.Empty(), exception);
        }
    }
}
