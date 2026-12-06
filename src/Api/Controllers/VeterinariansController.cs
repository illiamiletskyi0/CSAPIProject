using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Queries;
using Application.Veterinarians.Commands;
using Application.Veterinarians.Exceptions;
using Domain.Veterinarians;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[Route("veterinarians")]
[ApiController]
public class VeterinariansController(
    ISender sender,
    IVeterinarianQueries veterinarianQueries,
    ICurrentUser currentUser) : ControllerBase
{
    [Authorize(Policy = AuthPolicies.StaffRead)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VeterinarianDto>>> GetVeterinarians(
        [FromQuery] SearchVeterinarianDto request,
        CancellationToken cancellationToken)
    {
        var veterinarians = await veterinarianQueries.GetAll(
            request.FullName,
            request.Phone,
            request.Email,
            request.Address,
            request.CreatedAtFrom,
            request.CreatedAtTo,
            request.UpdatedAtFrom,
            request.UpdatedAtTo,
            cancellationToken);

        return veterinarians.Select(VeterinarianDto.FromDomainModel).ToList();
    }

    [Authorize(Policy = AuthPolicies.Veterinarian)]
    [HttpGet("me")]
    public async Task<ActionResult<VeterinarianDto>> GetMyVeterinarian(
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return new VeterinarianProfileNotFoundException().ToObjectResult();
        }

        var veterinarian = await veterinarianQueries.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);

        return veterinarian.Match<ActionResult<VeterinarianDto>>(
            entity => VeterinarianDto.FromDomainModel(entity),
            () => new VeterinarianProfileNotFoundException().ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.Veterinarian)]
    [HttpPost("me")]
    public async Task<ActionResult<VeterinarianDto>> CreateMyVeterinarian(
        [FromBody] CreateMyVeterinarianDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreateMyVeterinarianCommand
        {
            FullName = request.FullName,
            Phone = request.Phone,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<VeterinarianDto>>(
            entity => StatusCode(
                StatusCodes.Status201Created,
                VeterinarianDto.FromDomainModel(entity)),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.Veterinarian)]
    [HttpPut("me")]
    public async Task<ActionResult<VeterinarianDto>> UpdateMyVeterinarian(
        [FromBody] UpdateMyVeterinarianDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateMyVeterinarianCommand
        {
            FullName = request.FullName,
            Phone = request.Phone,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<VeterinarianDto>>(
            entity => VeterinarianDto.FromDomainModel(entity),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.Veterinarian)]
    [HttpPost("me/claim")]
    public async Task<ActionResult<VeterinarianDto>> ClaimVeterinarian(
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ClaimVeterinarianCommand(),
            cancellationToken);

        return result.Match<ActionResult<VeterinarianDto>>(
            entity => VeterinarianDto.FromDomainModel(entity),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.StaffRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VeterinarianDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var veterinarian = await veterinarianQueries.GetById(
            new VeterinarianId(id),
            cancellationToken);

        return veterinarian.Match<ActionResult<VeterinarianDto>>(
            entity => VeterinarianDto.FromDomainModel(entity),
            () => new VeterinarianNotFoundException(
                new VeterinarianId(id)).ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.VeterinarianManagement)]
    [HttpPost]
    public async Task<ActionResult<VeterinarianDto>> CreateVeterinarian(
        [FromBody] CreateVeterinarianDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreateVeterinarianCommand
        {
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<VeterinarianDto>>(
            entity => CreatedAtAction(
                nameof(GetById),
                new { id = entity.Id.Value },
                VeterinarianDto.FromDomainModel(entity)),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.VeterinarianManagement)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<VeterinarianDto>> UpdateVeterinarian(
        Guid id,
        [FromBody] UpdateVeterinarianDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateVeterinarianCommand
        {
            Id = id,
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<VeterinarianDto>>(
            entity => VeterinarianDto.FromDomainModel(entity),
            error => error.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.VeterinarianManagement)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteVeterinarian(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new DeleteVeterinarianCommand { Id = id },
            cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToObjectResult());
    }
}
