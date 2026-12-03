using Api.Dtos;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.Owners.Commands;
using Domain.Owners;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("owners")]
[ApiController]
public class OwnersController(
    ISender sender,
    IOwnerQueries ownerQueries,
    IPetQueries petQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OwnerDto>>> GetOwners(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var owners = await ownerQueries.GetAll(search, cancellationToken);
        return owners.Select(OwnerDto.FromDomainModel).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OwnerDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var owner = await ownerQueries.GetById(new OwnerId(id), cancellationToken);

        return owner.Match<ActionResult<OwnerDto>>(
            o => OwnerDto.FromDomainModel(o),
            () => NotFound());
    }

    [HttpGet("{id:guid}/pets")]
    public async Task<ActionResult<IReadOnlyList<PetDto>>> GetPets(
        Guid id,
        CancellationToken cancellationToken)
    {
        var ownerId = new OwnerId(id);
        var owner = await ownerQueries.GetById(ownerId, cancellationToken);

        if (owner.IsNone)
        {
            return NotFound();
        }

        var pets = await petQueries.GetByOwnerId(ownerId, cancellationToken);
        return pets.Select(PetDto.FromDomainModel).ToList();
    }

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
