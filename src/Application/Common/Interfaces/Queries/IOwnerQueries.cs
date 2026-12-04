using Application.Owners;
using Domain.Owners;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IOwnerQueries
{
    Task<IReadOnlyList<Owner>> GetAll(string? search, CancellationToken cancellationToken);
    Task<Option<Owner>> GetById(OwnerId id, CancellationToken cancellationToken);
    Task<Option<OwnerDetails>> GetDetails(OwnerId id, CancellationToken cancellationToken);
}
