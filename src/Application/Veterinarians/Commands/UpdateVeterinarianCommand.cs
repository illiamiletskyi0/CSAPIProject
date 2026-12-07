using Application.Common.Interfaces.Repositories;
using Application.Veterinarians.Exceptions;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Veterinarians.Commands;

public record UpdateVeterinarianCommand : IRequest<Either<VeterinarianException, Veterinarian>>
{
    public required Guid Id { get; init; }
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public string? Notes { get; init; }
}

public class UpdateVeterinarianCommandHandler(
    IVeterinarianRepository veterinarianRepository)
    : IRequestHandler<UpdateVeterinarianCommand, Either<VeterinarianException, Veterinarian>>
{
    public async Task<Either<VeterinarianException, Veterinarian>> Handle(
        UpdateVeterinarianCommand request,
        CancellationToken cancellationToken)
    {
        var veterinarianId = new VeterinarianId(request.Id);
        var veterinarian = await veterinarianRepository.GetById(
            veterinarianId,
            cancellationToken);

        return await veterinarian.MatchAsync(
            entity => UpdateEntity(entity, request, cancellationToken),
            () => new VeterinarianNotFoundException(veterinarianId));
    }

    private async Task<Either<VeterinarianException, Veterinarian>> UpdateEntity(
        Veterinarian veterinarian,
        UpdateVeterinarianCommand request,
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

                    if (existing.Id != veterinarian.Id)
                    {
                        return new VeterinarianAlreadyExistsException(
                            existing.Id,
                            $"Veterinarian with email '{request.Email}' already exists.");
                    }
                }
            }

            veterinarian.UpdateDetails(
                request.FullName,
                request.Phone,
                request.Email,
                request.Address,
                request.Notes);

            return await veterinarianRepository.Update(
                veterinarian,
                cancellationToken);
        }
        catch (Exception exception)
        {
            return new VeterinarianUnhandledException(
                veterinarian.Id,
                exception);
        }
    }
}
