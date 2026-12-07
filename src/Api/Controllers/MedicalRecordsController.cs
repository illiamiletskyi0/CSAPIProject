using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Queries;
using Application.MedicalRecords.Commands;
using Application.MedicalRecords.Exceptions;
using Domain.Appointments;
using Domain.MedicalRecords;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[ApiController]
public class MedicalRecordsController(
    ISender sender,
    IMedicalRecordQueries medicalRecordQueries,
    IOwnerQueries ownerQueries,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("medical-records")]
    public async Task<ActionResult<IReadOnlyList<MedicalRecordListItemDto>>> GetMedicalRecords(
        [FromQuery] SearchMedicalRecordDto request,
        CancellationToken cancellationToken)
    {
        OwnerId? ownerId = null;

        if (!currentUser.IsStaff)
        {
            var owner = await GetCurrentOwnerAsync(cancellationToken);

            if (owner.IsNone)
            {
                return new List<MedicalRecordListItemDto>();
            }

            ownerId = owner.Match(x => x.Id, () => OwnerId.Empty());
        }

        var petId = request.PetId is null
            ? (PetId?)null
            : new PetId(request.PetId.Value);
        var appointmentId = request.AppointmentId is null
            ? (AppointmentId?)null
            : new AppointmentId(request.AppointmentId.Value);
        var veterinarianId = request.VeterinarianId is null
            ? (VeterinarianId?)null
            : new VeterinarianId(request.VeterinarianId.Value);

        var medicalRecords = await medicalRecordQueries.GetAll(
            petId,
            appointmentId,
            veterinarianId,
            request.Type,
            request.Title,
            request.RecordedAtFrom,
            request.RecordedAtTo,
            request.NextDueAtFrom,
            request.NextDueAtTo,
            request.CreatedAtFrom,
            request.CreatedAtTo,
            request.UpdatedAtFrom,
            request.UpdatedAtTo,
            ownerId,
            cancellationToken);

        return medicalRecords
            .Select(MedicalRecordListItemDto.FromDomainModel)
            .ToList();
    }

    [HttpGet("medical-records/{id:guid}")]
    public async Task<ActionResult<MedicalRecordDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var medicalRecordId = new MedicalRecordId(id);
        var medicalRecord = await medicalRecordQueries.GetById(
            medicalRecordId,
            cancellationToken);

        if (medicalRecord.IsNone)
        {
            return new MedicalRecordNotFoundException(medicalRecordId)
                .ToObjectResult();
        }

        var entity = medicalRecord.Match(x => x, () => null!);

        if (!await CanAccessAsync(entity, cancellationToken))
        {
            return new MedicalRecordNotFoundException(medicalRecordId)
                .ToObjectResult();
        }

        return MedicalRecordDto.FromDomainModel(entity);
    }

    [Authorize(Policy = AuthPolicies.MedicalRecordManagement)]
    [HttpPost("pets/{petId:guid}/medical-records")]
    public async Task<ActionResult<MedicalRecordDto>> CreateMedicalRecord(
        Guid petId,
        [FromBody] CreateMedicalRecordDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreateMedicalRecordCommand
        {
            PetId = new PetId(petId),
            AppointmentId = request.AppointmentId is null
                ? null
                : new AppointmentId(request.AppointmentId.Value),
            VeterinarianId = request.VeterinarianId,
            Type = request.Type,
            Title = request.Title,
            Description = request.Description,
            RecordedAt = request.RecordedAt,
            NextDueAt = request.NextDueAt
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<MedicalRecordDto>>(
            medicalRecord => CreatedAtAction(
                nameof(GetById),
                new { id = medicalRecord.Id.Value },
                MedicalRecordDto.FromDomainModel(medicalRecord)),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.MedicalRecordManagement)]
    [HttpPut("medical-records/{id:guid}")]
    public async Task<ActionResult<MedicalRecordDto>> UpdateMedicalRecord(
        Guid id,
        [FromBody] UpdateMedicalRecordDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateMedicalRecordCommand
        {
            Id = id,
            Type = request.Type,
            Title = request.Title,
            Description = request.Description,
            RecordedAt = request.RecordedAt,
            NextDueAt = request.NextDueAt
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<MedicalRecordDto>>(
            medicalRecord => MedicalRecordDto.FromDomainModel(medicalRecord),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.MedicalRecordManagement)]
    [HttpDelete("medical-records/{id:guid}")]
    public async Task<IActionResult> DeleteMedicalRecord(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new DeleteMedicalRecordCommand { Id = id },
            cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToObjectResult());
    }

    private async Task<bool> CanAccessAsync(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken)
    {
        if (currentUser.IsStaff)
        {
            return true;
        }

        var owner = await GetCurrentOwnerAsync(cancellationToken);

        return owner.Match(
            x => medicalRecord.Pet?.OwnerId == x.Id,
            () => false);
    }

    private async Task<Option<Owner>> GetCurrentOwnerAsync(
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return Option<Owner>.None;
        }

        return await ownerQueries.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);
    }
}
