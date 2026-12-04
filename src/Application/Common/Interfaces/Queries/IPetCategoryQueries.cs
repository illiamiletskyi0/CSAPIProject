using Domain.PetCategories;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IPetCategoryQueries
{
    Task<IReadOnlyList<PetCategory>> GetAll(CancellationToken cancellationToken);
    Task<Option<PetCategory>> GetById(PetCategoryId id, CancellationToken cancellationToken);
}
