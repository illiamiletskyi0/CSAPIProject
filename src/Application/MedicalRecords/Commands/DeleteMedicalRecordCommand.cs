using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.MedicalRecords.Exceptions;
using Domain.MedicalRecords;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.MedicalRecords.Commands;

public record DeleteMedicalRecordCommand
    : IRequest<Either<MedicalRecordException, MedicalRecord>>
{
    public required Guid Id { get; init; }
}

public class DeleteMedicalRecordCommandHandler(
    IMedicalRecordRepository medicalRecordRepository,
    IVeterinarianRepository veterinarianRepository,
    ICurrentUser currentUser)
    : IRequestHandler<DeleteMedicalRecordCommand, Either<MedicalRecordException, MedicalRecord>>
{
    public async Task<Either<MedicalRecordException, MedicalRecord>> Handle(
        DeleteMedicalRecordCommand request,
        CancellationToken cancellationToken)
    {
        var medicalRecordId = new MedicalRecordId(request.Id);
        var medicalRecord = await medicalRecordRepository.GetById(
            medicalRecordId,
            cancellationToken);

        if (medicalRecord.IsNone)
        {
            return new MedicalRecordNotFoundException(medicalRecordId);
        }

        var entity = medicalRecord.Match(x => x, () => null!);

        if (currentUser.IsVeterinarian)
        {
            if (string.IsNullOrWhiteSpace(currentUser.UserId))
            {
                return new MedicalRecordForbiddenException();
            }

            var veterinarian = await veterinarianRepository.GetByExternalUserId(
                currentUser.UserId,
                cancellationToken);

            if (veterinarian.IsNone ||
                veterinarian.Match(x => x.Id, () => VeterinarianId.Empty()) !=
                entity.VeterinarianId)
            {
                return new MedicalRecordForbiddenException();
            }
        }

        try
        {
            await medicalRecordRepository.Delete(entity, cancellationToken);
            return entity;
        }
        catch (Exception exception)
        {
            return new MedicalRecordUnhandledException(
                entity.Id,
                exception);
        }
    }
}
