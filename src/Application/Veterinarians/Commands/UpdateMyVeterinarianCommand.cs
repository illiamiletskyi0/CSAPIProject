using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.Veterinarians.Exceptions;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Veterinarians.Commands;

public record UpdateMyVeterinarianCommand
    : IRequest<Either<VeterinarianException, Veterinarian>>
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class UpdateMyVeterinarianCommandHandler(
    IVeterinarianRepository veterinarianRepository,
    ICurrentUser currentUser)
    : IRequestHandler<UpdateMyVeterinarianCommand, Either<VeterinarianException, Veterinarian>>
{
    public async Task<Either<VeterinarianException, Veterinarian>> Handle(
        UpdateMyVeterinarianCommand request,
        CancellationToken cancellationToken)
    {
        var externalUserId = currentUser.UserId;

        if (string.IsNullOrWhiteSpace(externalUserId))
        {
            return new VeterinarianUnhandledException(
                VeterinarianId.Empty(),
                new InvalidOperationException("Authenticated user id is missing."));
        }

        try
        {
            var existing = await veterinarianRepository.GetByExternalUserId(
                externalUserId,
                cancellationToken);

            if (existing.IsNone)
            {
                return new VeterinarianProfileNotFoundException();
            }

            var veterinarian = existing.Match(x => x, () => null!);

            veterinarian.UpdateDetails(
                request.FullName,
                request.Phone,
                veterinarian.Email,
                request.Address,
                request.Notes);

            return await veterinarianRepository.Update(
                veterinarian,
                cancellationToken);
        }
        catch (Exception exception)
        {
            return new VeterinarianUnhandledException(
                VeterinarianId.Empty(),
                exception);
        }
    }
}
