using Application.Common.Interfaces.Repositories;
using Application.PetCategories.Exceptions;
using Domain.PetCategories;
using LanguageExt;
using MediatR;

namespace Application.PetCategories.Commands;

public record UpdatePetCategoryCommand : IRequest<Either<PetCategoryException, PetCategory>>
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}

public class UpdatePetCategoryCommandHandler(IPetCategoryRepository categoryRepository)
    : IRequestHandler<UpdatePetCategoryCommand, Either<PetCategoryException, PetCategory>>
{
    public async Task<Either<PetCategoryException, PetCategory>> Handle(
        UpdatePetCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var categoryId = new PetCategoryId(request.Id);
        var category = await categoryRepository.GetById(categoryId, cancellationToken);

        return await category.MatchAsync(
            existing => UpdateEntity(existing, request.Name.Trim(), cancellationToken),
            () => new PetCategoryNotFoundException(categoryId));
    }

    private async Task<Either<PetCategoryException, PetCategory>> UpdateEntity(
        PetCategory category,
        string name,
        CancellationToken cancellationToken)
    {
        var existingByName = await categoryRepository.GetByName(name, cancellationToken);

        return await existingByName.MatchAsync(
            other => other.Id == category.Id
                ? Save(category, name, cancellationToken)
                : Task.FromResult<Either<PetCategoryException, PetCategory>>(
                    new PetCategoryAlreadyExistsException(other.Id, name)),
            () => Save(category, name, cancellationToken));
    }

    private async Task<Either<PetCategoryException, PetCategory>> Save(
        PetCategory category,
        string name,
        CancellationToken cancellationToken)
    {
        try
        {
            category.Rename(name);
            return await categoryRepository.Update(category, cancellationToken);
        }
        catch (Exception exception)
        {
            return new PetCategoryUnhandledException(category.Id, exception);
        }
    }
}
