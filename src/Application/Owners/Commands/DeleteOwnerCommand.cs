using Application.Common.Interfaces.Repositories;
using Application.Owners.Exceptions;
using Domain.Owners;
using LanguageExt;
using MediatR;

namespace Application.Owners.Commands;

public record DeleteOwnerCommand : IRequest<Either<OwnerException, Owner>>
{
    public required Guid Id { get; init; }
}

public class DeleteOwnerCommandHandler(IOwnerRepository ownerRepository)
    : IRequestHandler<DeleteOwnerCommand, Either<OwnerException, Owner>>
{
    public async Task<Either<OwnerException, Owner>> Handle(
        DeleteOwnerCommand request,
        CancellationToken cancellationToken)
    {
        var ownerId = new OwnerId(request.Id);
        var owner = await ownerRepository.GetById(ownerId, cancellationToken);

        return await owner.MatchAsync(
            o => DeleteEntity(o, cancellationToken),
            () => new OwnerNotFoundException(ownerId));
    }

    private async Task<Either<OwnerException, Owner>> DeleteEntity(
        Owner owner,
        CancellationToken cancellationToken)
    {
        try
        {
            if (await ownerRepository.HasPets(owner.Id, cancellationToken))
            {
                return new OwnerHasPetsException(owner.Id);
            }

            await ownerRepository.Delete(owner, cancellationToken);
            return owner;
        }
        catch (Exception exception)
        {
            return new OwnerUnhandledException(owner.Id, exception);
        }
    }
}
