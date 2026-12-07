using Application.Common.Interfaces.Repositories;
using Application.Veterinarians.Exceptions;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Veterinarians.Commands;

public record CreateVeterinarianCommand : IRequest<Either<VeterinarianException, Veterinarian>>
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class CreateVeterinarianCommandHandler(
    IVeterinarianRepository veterinarianRepository)
    : IRequestHandler<CreateVeterinarianCommand, Either<VeterinarianException, Veterinarian>>
{
    public async Task<Either<VeterinarianException, Veterinarian>> Handle(
        CreateVeterinarianCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var existingByEmail = await veterinarianRepository.GetByEmail(
                    request.Email,
                    cancellationToken);

                if (existingByEmail.IsSome)
                {
                    var existing = existingByEmail.Match(x => x, () => null!);
                    return new VeterinarianAlreadyExistsException(
                        existing.Id,
                        $"Veterinarian with email '{request.Email}' already exists.");
                }
            }

            var veterinarian = Veterinarian.New(
                VeterinarianId.New(),
                request.FullName,
                request.Phone,
                request.Email,
                request.Address,
                request.Notes);

            return await veterinarianRepository.Add(veterinarian, cancellationToken);
        }
        catch (Exception exception)
        {
            return new VeterinarianUnhandledException(
                VeterinarianId.Empty(),
                exception);
        }
    }
}
