using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.Owners.Exceptions;
using Domain.Owners;
using LanguageExt;
using MediatR;

namespace Application.Owners.Commands;

public record UpdateMyOwnerCommand : IRequest<Either<OwnerException, Owner>>
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class UpdateMyOwnerCommandHandler(
    IOwnerRepository ownerRepository,
    ICurrentUser currentUser)
    : IRequestHandler<UpdateMyOwnerCommand, Either<OwnerException, Owner>>
{
    public async Task<Either<OwnerException, Owner>> Handle(
        UpdateMyOwnerCommand request,
        CancellationToken cancellationToken)
    {
        var externalUserId = currentUser.UserId;

        if (string.IsNullOrWhiteSpace(externalUserId))
        {
            return new OwnerUnhandledException(
                OwnerId.Empty(),
                new InvalidOperationException("Authenticated user id is missing."));
        }

        try
        {
            var existing = await ownerRepository.GetByExternalUserId(
                externalUserId,
                cancellationToken);

            if (existing.IsNone)
            {
                return new OwnerProfileNotFoundException();
            }

            var owner = existing.Match(x => x, () => null!);

            owner.UpdateDetails(
                request.FullName,
                request.Phone,
                owner.Email,
                request.Address,
                request.Notes);

            return await ownerRepository.Update(owner, cancellationToken);
        }
        catch (Exception exception)
        {
            return new OwnerUnhandledException(OwnerId.Empty(), exception);
        }
    }
}
