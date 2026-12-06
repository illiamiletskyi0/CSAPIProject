using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.Veterinarians.Exceptions;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Veterinarians.Commands;

public record CreateMyVeterinarianCommand
    : IRequest<Either<VeterinarianException, Veterinarian>>
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class CreateMyVeterinarianCommandHandler(
    IVeterinarianRepository veterinarianRepository,
    ICurrentUser currentUser)
    : IRequestHandler<CreateMyVeterinarianCommand, Either<VeterinarianException, Veterinarian>>
{
    public async Task<Either<VeterinarianException, Veterinarian>> Handle(
        CreateMyVeterinarianCommand request,
        CancellationToken cancellationToken)
    {
        var externalUserId = currentUser.UserId;
        var email = currentUser.Email;

        if (string.IsNullOrWhiteSpace(externalUserId))
        {
            return new VeterinarianUnhandledException(
                VeterinarianId.Empty(),
                new InvalidOperationException("Authenticated user id is missing."));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return new VeterinarianEmailMissingException();
        }

        try
        {
            var existingByExternalUser = await veterinarianRepository.GetByExternalUserId(
                externalUserId,
                cancellationToken);

            if (existingByExternalUser.IsSome)
            {
                var veterinarian = existingByExternalUser.Match(x => x, () => null!);
                return new VeterinarianAlreadyExistsException(
                    veterinarian.Id,
                    "Veterinarian profile already exists for the current user.");
            }

            var existingByEmail = await veterinarianRepository.GetByEmail(
                email,
                cancellationToken);

            if (existingByEmail.IsSome)
            {
                var veterinarian = existingByEmail.Match(x => x, () => null!);

                if (veterinarian.ExternalUserId is not null)
                {
                    return veterinarian.ExternalUserId == externalUserId
                        ? veterinarian
                        : new VeterinarianAlreadyLinkedException(veterinarian.Id);
                }

                veterinarian.LinkExternalUser(externalUserId);
                return await veterinarianRepository.Update(
                    veterinarian,
                    cancellationToken);
            }

            var newVeterinarian = Veterinarian.New(
                VeterinarianId.New(),
                request.FullName,
                request.Phone,
                email,
                request.Address,
                request.Notes,
                externalUserId);

            return await veterinarianRepository.Add(
                newVeterinarian,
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
