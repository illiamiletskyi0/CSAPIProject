using Domain.Pets;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IPetRepository
{
    Task<Option<Pet>> GetById(PetId id, CancellationToken cancellationToken);
    Task<Option<Pet>> GetByTitle(string title, CancellationToken cancellationToken);
    Task<Option<Pet>> GetByMicrochipId(string microchipId, CancellationToken cancellationToken);
    Task<Pet> Add(Pet pet, CancellationToken cancellationToken);
    Task<Pet> Update(Pet pet, CancellationToken cancellationToken);
    Task Delete(Pet pet, CancellationToken cancellationToken);
}
