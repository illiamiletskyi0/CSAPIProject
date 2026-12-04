using Application.Owners;
using Domain.Owners;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IOwnerQueries
{
    Task<IReadOnlyList<Owner>> GetAll(
        string? fullName,
        string? phone,
        string? email,
        string? address,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        DateTime? updatedAtFrom,
        DateTime? updatedAtTo,
        CancellationToken cancellationToken);
    Task<Option<Owner>> GetById(OwnerId id, CancellationToken cancellationToken);
    Task<Option<OwnerDetails>> GetDetails(OwnerId id, CancellationToken cancellationToken);
}
