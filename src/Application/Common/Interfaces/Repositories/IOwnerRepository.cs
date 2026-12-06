using Domain.Owners;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IOwnerRepository
{
    Task<Option<Owner>> GetById(OwnerId id, CancellationToken cancellationToken);
    Task<Option<Owner>> GetByEmail(string email, CancellationToken cancellationToken);
    Task<Option<Owner>> GetByExternalUserId(
        string externalUserId,
        CancellationToken cancellationToken);
    Task<Owner> Add(Owner owner, CancellationToken cancellationToken);
    Task<Owner> Update(Owner owner, CancellationToken cancellationToken);
    Task Delete(Owner owner, CancellationToken cancellationToken);
    Task<bool> HasPets(OwnerId id, CancellationToken cancellationToken);
}
