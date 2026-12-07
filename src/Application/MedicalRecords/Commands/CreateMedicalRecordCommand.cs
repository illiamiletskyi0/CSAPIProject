using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Repositories;
using Application.MedicalRecords.Exceptions;
using Domain.Appointments;
using Domain.MedicalRecords;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;

namespace Application.MedicalRecords.Commands;

public record CreateMedicalRecordCommand
    : IRequest<Either<MedicalRecordException, MedicalRecord>>
{
    public required PetId PetId { get; init; }
    public AppointmentId? AppointmentId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public required MedicalRecordType Type { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required DateTime RecordedAt { get; init; }
    public DateTime? NextDueAt { get; init; }
}

public class CreateMedicalRecordCommandHandler(
    IMedicalRecordRepository medicalRecordRepository,
    IPetRepository petRepository,
    IVeterinarianRepository veterinarianRepository,
    IAppointmentRepository appointmentRepository,
    ICurrentUser currentUser)
    : IRequestHandler<CreateMedicalRecordCommand, Either<MedicalRecordException, MedicalRecord>>
{
    public async Task<Either<MedicalRecordException, MedicalRecord>> Handle(
        CreateMedicalRecordCommand request,
        CancellationToken cancellationToken)
    {
        var pet = await petRepository.GetById(request.PetId, cancellationToken);

        if (pet.IsNone)
        {
            return new MedicalRecordPetNotFoundException(request.PetId);
        }

        var veterinarianId = await ResolveVeterinarianIdAsync(
            request,
            cancellationToken);

        if (veterinarianId.IsLeft)
        {
            return veterinarianId.Match<MedicalRecordException>(
                _ => new MedicalRecordForbiddenException(),
                error => error);
        }

        var resolvedVeterinarianId = veterinarianId.Match<VeterinarianId>(
            id => id,
            _ => VeterinarianId.Empty());

        var veterinarian = await veterinarianRepository.GetById(
            resolvedVeterinarianId,
            cancellationToken);

        if (veterinarian.IsNone)
        {
            return new MedicalRecordVeterinarianNotFoundException(
                resolvedVeterinarianId);
        }

        if (request.AppointmentId is not null)
        {
            var appointment = await appointmentRepository.GetById(
                request.AppointmentId,
                cancellationToken);

            if (appointment.IsNone)
            {
                return new MedicalRecordAppointmentNotFoundException(
                    request.AppointmentId);
            }

            var appointmentEntity = appointment.Match(x => x, () => null!);

            if (appointmentEntity.PetId != request.PetId)
            {
                return new MedicalRecordAppointmentPetMismatchException(
                    request.AppointmentId,
                    request.PetId);
            }

            if (currentUser.IsVeterinarian &&
                appointmentEntity.VeterinarianId != resolvedVeterinarianId)
            {
                return new MedicalRecordForbiddenException();
            }
        }

        try
        {
            var medicalRecord = MedicalRecord.New(
                MedicalRecordId.New(),
                request.PetId,
                request.AppointmentId,
                resolvedVeterinarianId,
                request.Type,
                request.Title,
                request.Description,
                request.RecordedAt,
                request.NextDueAt);

            return await medicalRecordRepository.Add(
                medicalRecord,
                cancellationToken);
        }
        catch (Exception exception)
        {
            return new MedicalRecordUnhandledException(
                MedicalRecordId.Empty(),
                exception);
        }
    }

    private async Task<Either<MedicalRecordException, VeterinarianId>>
        ResolveVeterinarianIdAsync(
            CreateMedicalRecordCommand request,
            CancellationToken cancellationToken)
    {
        if (!currentUser.IsVeterinarian)
        {
            if (request.VeterinarianId is null ||
                request.VeterinarianId == Guid.Empty)
            {
                return new MedicalRecordVeterinarianRequiredException();
            }

            return new VeterinarianId(request.VeterinarianId.Value);
        }

        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return new MedicalRecordForbiddenException();
        }

        var veterinarian = await veterinarianRepository.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);

        return veterinarian.Match<Either<MedicalRecordException, VeterinarianId>>(
            entity => entity.Id,
            () => new MedicalRecordForbiddenException());
    }
}
