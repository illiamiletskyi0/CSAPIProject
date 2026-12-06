using Domain.Owners;
using Domain.Pets;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IPetQueries
{
    Task<IReadOnlyList<Pet>> GetAll(CancellationToken cancellationToken);

    Task<IReadOnlyList<Pet>> Filter(
        string? microchipId,
        string? name,
        Species? species,
        int? ageYearsFrom,
        int? ageYearsTo,
        bool? isVaccinated,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        OwnerId? ownerId,
        CancellationToken cancellationToken);

    Task<Option<Pet>> GetById(PetId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Pet>> GetByOwnerId(
        OwnerId ownerId,
        CancellationToken cancellationToken);
}
