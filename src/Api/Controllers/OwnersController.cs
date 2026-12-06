using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Queries;
using Application.Owners.Commands;
using Application.Owners.Exceptions;
using Domain.Owners;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[Route("owners")]
[ApiController]
public class OwnersController(
    ISender sender,
    IOwnerQueries ownerQueries,
    ICurrentUser currentUser) : ControllerBase
{
    [Authorize(Policy = AuthPolicies.StaffRead)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OwnerDto>>> GetOwners(
        [FromQuery] SearchOwnerDto request,
        CancellationToken cancellationToken)
    {
        var owners = await ownerQueries.GetAll(
            request.FullName,
            request.Phone,
            request.Email,
            request.Address,
            request.CreatedAtFrom,
            request.CreatedAtTo,
            request.UpdatedAtFrom,
            request.UpdatedAtTo,
            cancellationToken);

        return owners.Select(OwnerDto.FromDomainModel).ToList();
    }

    [HttpGet("me")]
    public async Task<ActionResult<OwnerDto>> GetMyOwner(
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return new OwnerProfileNotFoundException().ToObjectResult();
        }

        var owner = await ownerQueries.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);

        return owner.Match<ActionResult<OwnerDto>>(
            o => OwnerDto.FromDomainModel(o),
            () => new OwnerProfileNotFoundException().ToObjectResult());
    }

    [HttpPost("me")]
    public async Task<ActionResult<OwnerDto>> CreateMyOwner(
        [FromBody] CreateMyOwnerDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreateMyOwnerCommand
        {
            FullName = request.FullName,
            Phone = request.Phone,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<OwnerDto>>(
            o => StatusCode(
                StatusCodes.Status201Created,
                OwnerDto.FromDomainModel(o)),
            e => e.ToObjectResult());
    }

    [HttpPut("me")]
    public async Task<ActionResult<OwnerDto>> UpdateMyOwner(
        [FromBody] UpdateMyOwnerDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateMyOwnerCommand
        {
            FullName = request.FullName,
            Phone = request.Phone,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<OwnerDto>>(
            o => OwnerDto.FromDomainModel(o),
            e => e.ToObjectResult());
    }

    [HttpPost("me/claim")]
    public async Task<ActionResult<OwnerDto>> ClaimOwner(
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ClaimOwnerCommand(),
            cancellationToken);

        return result.Match<ActionResult<OwnerDto>>(
            o => OwnerDto.FromDomainModel(o),
            e => e.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.StaffRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OwnerDetailsDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var owner = await ownerQueries.GetDetails(new OwnerId(id), cancellationToken);

        return owner.Match<ActionResult<OwnerDetailsDto>>(
            details => OwnerDetailsDto.FromDomainModel(details),
            () => new OwnerNotFoundException(new OwnerId(id)).ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.OwnerManagement)]
    [HttpPost]
    public async Task<ActionResult<OwnerDto>> CreateOwner(
        [FromBody] CreateOwnerDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreateOwnerCommand
        {
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<OwnerDto>>(
            o => CreatedAtAction(
                nameof(GetById),
                new { id = o.Id.Value },
                OwnerDto.FromDomainModel(o)),
            e => e.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.OwnerManagement)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<OwnerDto>> UpdateOwner(
        Guid id,
        [FromBody] UpdateOwnerDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateOwnerCommand
        {
            Id = id,
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            Notes = request.Notes
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<OwnerDto>>(
            o => OwnerDto.FromDomainModel(o),
            e => e.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.OwnerManagement)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteOwner(
        Guid id,
        CancellationToken cancellationToken)
    {
        var input = new DeleteOwnerCommand { Id = id };
        var result = await sender.Send(input, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            e => e.ToObjectResult());
    }
}
