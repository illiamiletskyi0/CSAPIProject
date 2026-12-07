using Domain.PetCategories;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IPetCategoryRepository
{
    Task<Option<PetCategory>> GetById(PetCategoryId id, CancellationToken cancellationToken);
    Task<Option<PetCategory>> GetByName(string name, CancellationToken cancellationToken);
    Task<IReadOnlyList<PetCategory>> GetByIds(
        IReadOnlyCollection<PetCategoryId> ids,
        CancellationToken cancellationToken);
    Task<PetCategory> Add(PetCategory category, CancellationToken cancellationToken);
    Task<PetCategory> Update(PetCategory category, CancellationToken cancellationToken);
    Task Delete(PetCategory category, CancellationToken cancellationToken);
    Task<bool> IsInUse(PetCategoryId id, CancellationToken cancellationToken);
}
