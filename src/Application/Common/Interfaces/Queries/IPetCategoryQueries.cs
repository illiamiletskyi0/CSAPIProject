using Application.PetCategories;
using Domain.PetCategories;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IPetCategoryQueries
{
    Task<IReadOnlyList<PetCategory>> GetAll(
        string? name,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        CancellationToken cancellationToken);
    Task<Option<PetCategory>> GetById(PetCategoryId id, CancellationToken cancellationToken);
    Task<Option<PetCategoryDetails>> GetDetails(
        PetCategoryId id,
        CancellationToken cancellationToken);
}
