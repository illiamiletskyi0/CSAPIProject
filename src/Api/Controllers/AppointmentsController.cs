using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Appointments.Commands;
using Application.Appointments.Exceptions;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Queries;
using Domain.Appointments;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[Route("appointments")]
[ApiController]
public class AppointmentsController(
    ISender sender,
    IAppointmentQueries appointmentQueries,
    IOwnerQueries ownerQueries,
    IVeterinarianQueries veterinarianQueries,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentListItemDto>>> GetAppointments(
        [FromQuery] SearchAppointmentDto request,
        CancellationToken cancellationToken)
    {
        OwnerId? ownerId = null;
        var veterinarianId = request.VeterinarianId is null
            ? (VeterinarianId?)null
            : new VeterinarianId(request.VeterinarianId.Value);
        var petId = request.PetId is null ? (PetId?)null : new PetId(request.PetId.Value);

        if (currentUser.IsManagementStaff)
        {
            var allAppointments = await appointmentQueries.GetAll(
                petId,
                veterinarianId,
                request.Status,
                request.ScheduledAtFrom,
                request.ScheduledAtTo,
                request.DurationMinutes,
                request.Reason,
                request.CreatedAtFrom,
                request.CreatedAtTo,
                request.UpdatedAtFrom,
                request.UpdatedAtTo,
                ownerId,
                cancellationToken);

            return allAppointments
                .Select(AppointmentListItemDto.FromDomainModel)
                .ToList();
        }

        if (currentUser.IsVeterinarian)
        {
            var veterinarian = await GetCurrentVeterinarianAsync(cancellationToken);

            if (veterinarian.IsNone)
            {
                return new List<AppointmentListItemDto>();
            }

            veterinarianId = veterinarian.Match(x => x.Id, () => VeterinarianId.Empty());

            var appointments = await appointmentQueries.GetAll(
                petId,
                veterinarianId,
                request.Status,
                request.ScheduledAtFrom,
                request.ScheduledAtTo,
                request.DurationMinutes,
                request.Reason,
                request.CreatedAtFrom,
                request.CreatedAtTo,
                request.UpdatedAtFrom,
                request.UpdatedAtTo,
                null,
                cancellationToken);

            return appointments
                .Select(AppointmentListItemDto.FromDomainModel)
                .ToList();
        }

        var owner = await GetCurrentOwnerAsync(cancellationToken);

        if (owner.IsNone)
        {
            return new List<AppointmentListItemDto>();
        }

        ownerId = owner.Match(x => x.Id, () => OwnerId.Empty());

        var ownerAppointments = await appointmentQueries.GetAll(
            petId,
            veterinarianId,
            request.Status,
            request.ScheduledAtFrom,
            request.ScheduledAtTo,
            request.DurationMinutes,
            request.Reason,
            request.CreatedAtFrom,
            request.CreatedAtTo,
            request.UpdatedAtFrom,
            request.UpdatedAtTo,
            ownerId,
            cancellationToken);

        return ownerAppointments
            .Select(AppointmentListItemDto.FromDomainModel)
            .ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var appointment = await appointmentQueries.GetById(
            new AppointmentId(id),
            cancellationToken);

        if (appointment.IsNone)
        {
            return new AppointmentNotFoundException(
                new AppointmentId(id)).ToObjectResult();
        }

        var entity = appointment.Match(x => x, () => null!);

        if (!await CanAccessAppointmentAsync(entity, cancellationToken))
        {
            return new AppointmentNotFoundException(
                new AppointmentId(id)).ToObjectResult();
        }

        return AppointmentDto.FromDomainModel(entity);
    }

    [Authorize(Policy = AuthPolicies.AppointmentManagement)]
    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> CreateAppointment(
        [FromBody] CreateAppointmentDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreateAppointmentCommand
        {
            PetId = new PetId(request.PetId),
            VeterinarianId = new VeterinarianId(request.VeterinarianId),
            ScheduledAt = request.ScheduledAt,
            DurationMinutes = request.DurationMinutes,
            Reason = request.Reason,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<AppointmentDto>>(
            appointment => CreatedAtAction(
                nameof(GetById),
                new { id = appointment.Id.Value },
                AppointmentDto.FromDomainModel(appointment)),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.AppointmentManagement)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AppointmentDto>> UpdateAppointment(
        Guid id,
        [FromBody] UpdateAppointmentDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateAppointmentCommand
        {
            Id = id,
            PetId = new PetId(request.PetId),
            VeterinarianId = new VeterinarianId(request.VeterinarianId),
            ScheduledAt = request.ScheduledAt,
            DurationMinutes = request.DurationMinutes,
            Reason = request.Reason,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<AppointmentDto>>(
            appointment => AppointmentDto.FromDomainModel(appointment),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.AppointmentStatusManagement)]
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<AppointmentDto>> UpdateStatus(
        Guid id,
        [FromBody] UpdateAppointmentStatusDto request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ChangeAppointmentStatusCommand
            {
                Id = id,
                Status = request.Status
            },
            cancellationToken);

        return result.Match<ActionResult<AppointmentDto>>(
            appointment => AppointmentDto.FromDomainModel(appointment),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.AppointmentManagement)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAppointment(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new DeleteAppointmentCommand { Id = id },
            cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToObjectResult());
    }

    private async Task<bool> CanAccessAppointmentAsync(
        Appointment appointment,
        CancellationToken cancellationToken)
    {
        if (currentUser.IsManagementStaff)
        {
            return true;
        }

        if (currentUser.IsVeterinarian)
        {
            var veterinarian = await GetCurrentVeterinarianAsync(cancellationToken);

            return veterinarian.Match(
                x => x.Id == appointment.VeterinarianId,
                () => false);
        }

        var owner = await GetCurrentOwnerAsync(cancellationToken);

        return owner.Match(
            x => x.Id == appointment.Pet?.OwnerId,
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

    private async Task<Option<Veterinarian>> GetCurrentVeterinarianAsync(
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return Option<Veterinarian>.None;
        }

        return await veterinarianQueries.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);
    }
}
