using Application.Common.Interfaces.Repositories;
using Application.Owners.Exceptions;
using Domain.Owners;
using LanguageExt;
using MediatR;

namespace Application.Owners.Commands;

public record CreateOwnerCommand : IRequest<Either<OwnerException, Owner>>
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class CreateOwnerCommandHandler(IOwnerRepository ownerRepository)
    : IRequestHandler<CreateOwnerCommand, Either<OwnerException, Owner>>
{
    public async Task<Either<OwnerException, Owner>> Handle(
        CreateOwnerCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var owner = Owner.New(
                OwnerId.New(),
                request.FullName,
                request.Phone,
                request.Email,
                request.Address,
                request.Notes);

            return await ownerRepository.Add(owner, cancellationToken);
        }
        catch (Exception exception)
        {
            return new OwnerUnhandledException(OwnerId.Empty(), exception);
        }
    }
}
