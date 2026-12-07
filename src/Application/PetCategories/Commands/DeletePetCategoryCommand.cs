using Application.Common.Interfaces.Repositories;
using Application.PetCategories.Exceptions;
using Domain.PetCategories;
using LanguageExt;
using MediatR;

namespace Application.PetCategories.Commands;

public record DeletePetCategoryCommand : IRequest<Either<PetCategoryException, PetCategory>>
{
    public required Guid Id { get; init; }
}

public class DeletePetCategoryCommandHandler(IPetCategoryRepository categoryRepository)
    : IRequestHandler<DeletePetCategoryCommand, Either<PetCategoryException, PetCategory>>
{
    public async Task<Either<PetCategoryException, PetCategory>> Handle(
        DeletePetCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var categoryId = new PetCategoryId(request.Id);
        var category = await categoryRepository.GetById(categoryId, cancellationToken);

        return await category.MatchAsync(
            existing => DeleteEntity(existing, cancellationToken),
            () => new PetCategoryNotFoundException(categoryId));
    }

    private async Task<Either<PetCategoryException, PetCategory>> DeleteEntity(
        PetCategory category,
        CancellationToken cancellationToken)
    {
        try
        {
            if (await categoryRepository.IsInUse(category.Id, cancellationToken))
            {
                return new PetCategoryInUseException(category.Id);
            }

            await categoryRepository.Delete(category, cancellationToken);
            return category;
        }
        catch (Exception exception)
        {
            return new PetCategoryUnhandledException(category.Id, exception);
        }
    }
}
