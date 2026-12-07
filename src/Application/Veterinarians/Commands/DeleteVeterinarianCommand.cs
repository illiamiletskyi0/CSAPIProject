using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Application.Veterinarians.Exceptions;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.Veterinarians.Commands;

public record DeleteVeterinarianCommand : IRequest<Either<VeterinarianException, Veterinarian>>
{
    public required Guid Id { get; init; }
}

public class DeleteVeterinarianCommandHandler(
    IVeterinarianRepository veterinarianRepository,
    IMedicalRecordQueries medicalRecordQueries)
    : IRequestHandler<DeleteVeterinarianCommand, Either<VeterinarianException, Veterinarian>>
{
    public async Task<Either<VeterinarianException, Veterinarian>> Handle(
        DeleteVeterinarianCommand request,
        CancellationToken cancellationToken)
    {
        var veterinarianId = new VeterinarianId(request.Id);
        var veterinarian = await veterinarianRepository.GetById(
            veterinarianId,
            cancellationToken);

        return await veterinarian.MatchAsync(
            entity => DeleteEntity(entity, cancellationToken),
            () => new VeterinarianNotFoundException(veterinarianId));
    }

    private async Task<Either<VeterinarianException, Veterinarian>> DeleteEntity(
        Veterinarian veterinarian,
        CancellationToken cancellationToken)
    {
        if (await medicalRecordQueries.AnyForVeterinarian(
                veterinarian.Id,
                cancellationToken))
        {
            return new VeterinarianHasMedicalRecordsException(veterinarian.Id);
        }

        try
        {
            await veterinarianRepository.Delete(veterinarian, cancellationToken);
            return veterinarian;
        }
        catch (Exception exception)
        {
            return new VeterinarianUnhandledException(
                veterinarian.Id,
                exception);
        }
    }
}
