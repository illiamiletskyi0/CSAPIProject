using Domain.Veterinarians;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IVeterinarianRepository
{
    Task<Option<Veterinarian>> GetById(
        VeterinarianId id,
        CancellationToken cancellationToken);

    Task<Option<Veterinarian>> GetByEmail(
        string email,
        CancellationToken cancellationToken);

    Task<Option<Veterinarian>> GetByExternalUserId(
        string externalUserId,
        CancellationToken cancellationToken);

    Task<Veterinarian> Add(
        Veterinarian veterinarian,
        CancellationToken cancellationToken);

    Task<Veterinarian> Update(
        Veterinarian veterinarian,
        CancellationToken cancellationToken);

    Task Delete(
        Veterinarian veterinarian,
        CancellationToken cancellationToken);
}
