using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.Owners.Exceptions;
using Domain.Owners;
using LanguageExt;
using MediatR;

namespace Application.Owners.Commands;

public record ClaimOwnerCommand : IRequest<Either<OwnerException, Owner>>;

public class ClaimOwnerCommandHandler(
    IOwnerRepository ownerRepository,
    ICurrentUser currentUser)
    : IRequestHandler<ClaimOwnerCommand, Either<OwnerException, Owner>>
{
    public async Task<Either<OwnerException, Owner>> Handle(
        ClaimOwnerCommand request,
        CancellationToken cancellationToken)
    {
        var externalUserId = currentUser.UserId;
        var email = currentUser.Email;

        if (string.IsNullOrWhiteSpace(externalUserId))
        {
            return new OwnerUnhandledException(
                OwnerId.Empty(),
                new InvalidOperationException("Authenticated user id is missing."));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return new OwnerEmailMissingException();
        }

        try
        {
            var existingByExternalUser = await ownerRepository.GetByExternalUserId(
                externalUserId,
                cancellationToken);

            if (existingByExternalUser.IsSome)
            {
                return existingByExternalUser.Match(x => x, () => null!);
            }

            var existingByEmail = await ownerRepository.GetByEmail(
                email,
                cancellationToken);

            if (existingByEmail.IsNone)
            {
                return new OwnerEmailNotFoundException(email);
            }

            var owner = existingByEmail.Match(x => x, () => null!);

            if (owner.ExternalUserId is not null)
            {
                return owner.ExternalUserId == externalUserId
                    ? owner
                    : new OwnerAlreadyLinkedException(owner.Id);
            }

            owner.LinkExternalUser(externalUserId);
            return await ownerRepository.Update(owner, cancellationToken);
        }
        catch (Exception exception)
        {
            return new OwnerUnhandledException(OwnerId.Empty(), exception);
        }
    }
}
