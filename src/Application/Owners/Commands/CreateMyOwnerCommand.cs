using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.Owners.Exceptions;
using Domain.Owners;
using LanguageExt;
using MediatR;

namespace Application.Owners.Commands;

public record CreateMyOwnerCommand : IRequest<Either<OwnerException, Owner>>
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class CreateMyOwnerCommandHandler(
    IOwnerRepository ownerRepository,
    ICurrentUser currentUser)
    : IRequestHandler<CreateMyOwnerCommand, Either<OwnerException, Owner>>
{
    public async Task<Either<OwnerException, Owner>> Handle(
        CreateMyOwnerCommand request,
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
                var owner = existingByExternalUser.Match(x => x, () => null!);
                return new OwnerAlreadyExistsException(
                    owner.Id,
                    "Owner profile already exists for the current user.");
            }

            var existingByEmail = await ownerRepository.GetByEmail(
                email,
                cancellationToken);

            if (existingByEmail.IsSome)
            {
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

            var newOwner = Owner.New(
                OwnerId.New(),
                request.FullName,
                request.Phone,
                email,
                request.Address,
                request.Notes,
                externalUserId);

            return await ownerRepository.Add(newOwner, cancellationToken);
        }
        catch (Exception exception)
        {
            return new OwnerUnhandledException(OwnerId.Empty(), exception);
        }
    }
}
