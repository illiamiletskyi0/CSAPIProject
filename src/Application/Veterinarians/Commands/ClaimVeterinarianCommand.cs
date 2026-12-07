using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.Veterinarians.Exceptions;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Veterinarians.Commands;

public record ClaimVeterinarianCommand
    : IRequest<Either<VeterinarianException, Veterinarian>>;

public class ClaimVeterinarianCommandHandler(
    IVeterinarianRepository veterinarianRepository,
    ICurrentUser currentUser)
    : IRequestHandler<ClaimVeterinarianCommand, Either<VeterinarianException, Veterinarian>>
{
    public async Task<Either<VeterinarianException, Veterinarian>> Handle(
        ClaimVeterinarianCommand request,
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
                return existingByExternalUser.Match(x => x, () => null!);
            }

            var existingByEmail = await veterinarianRepository.GetByEmail(
                email,
                cancellationToken);

            if (existingByEmail.IsNone)
            {
                return new VeterinarianEmailNotFoundException(email);
            }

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
        catch (Exception exception)
        {
            return new VeterinarianUnhandledException(
                VeterinarianId.Empty(),
                exception);
        }
    }
}
