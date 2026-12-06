using Application.Common.Interfaces.Repositories;
using Application.Owners.Exceptions;
using Domain.Owners;
using LanguageExt;
using MediatR;

namespace Application.Owners.Commands;

public record UpdateOwnerCommand : IRequest<Either<OwnerException, Owner>>
{
    public required Guid Id { get; init; }
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class UpdateOwnerCommandHandler(IOwnerRepository ownerRepository)
    : IRequestHandler<UpdateOwnerCommand, Either<OwnerException, Owner>>
{
    public async Task<Either<OwnerException, Owner>> Handle(
        UpdateOwnerCommand request,
        CancellationToken cancellationToken)
    {
        var ownerId = new OwnerId(request.Id);
        var owner = await ownerRepository.GetById(ownerId, cancellationToken);

        return await owner.MatchAsync(
            o => UpdateEntity(o, request, cancellationToken),
            () => new OwnerNotFoundException(ownerId));
    }

    private async Task<Either<OwnerException, Owner>> UpdateEntity(
        Owner owner,
        UpdateOwnerCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var existingByEmail = await ownerRepository.GetByEmail(
                    request.Email,
                    cancellationToken);

                if (existingByEmail.IsSome)
                {
                    var existing = existingByEmail.Match(x => x, () => null!);

                    if (existing.Id != owner.Id)
                    {
                        return new OwnerAlreadyExistsException(
                            existing.Id,
                            $"Owner with email '{request.Email}' already exists.");
                    }
                }
            }

            owner.UpdateDetails(
                request.FullName,
                request.Phone,
                request.Email,
                request.Address,
                request.Notes);

            return await ownerRepository.Update(owner, cancellationToken);
        }
        catch (Exception exception)
        {
            return new OwnerUnhandledException(owner.Id, exception);
        }
    }
}
