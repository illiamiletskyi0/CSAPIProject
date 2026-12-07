using Domain.Veterinarians;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IVeterinarianQueries
{
    Task<IReadOnlyList<Veterinarian>> GetAll(
        string? fullName,
        string? phone,
        string? email,
        string? address,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        DateTime? updatedAtFrom,
        DateTime? updatedAtTo,
        CancellationToken cancellationToken);

    Task<Option<Veterinarian>> GetById(
        VeterinarianId id,
        CancellationToken cancellationToken);

    Task<Option<Veterinarian>> GetByExternalUserId(
        string externalUserId,
        CancellationToken cancellationToken);
}
