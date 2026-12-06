using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Queries;
using Application.Pets.Commands;
using Application.Pets.Exceptions;
using Domain.Owners;
using Domain.Pets;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[Route("pets")]
[ApiController]
public class PetsController(
    ISender sender,
    IPetQueries petQueries,
    IOwnerQueries ownerQueries,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PetDto>>> GetPets(
        CancellationToken cancellationToken)
    {
        if (currentUser.IsStaff)
        {
            var allPets = await petQueries.GetAll(cancellationToken);
            return allPets.Select(PetDto.FromDomainModel).ToList();
        }

        var owner = await GetCurrentOwnerAsync(cancellationToken);

        if (owner.IsNone)
        {
            return new List<PetDto>();
        }

        var ownerId = owner.Match(x => x.Id, () => OwnerId.Empty());
        var pets = await petQueries.GetByOwnerId(ownerId, cancellationToken);

        return pets.Select(PetDto.FromDomainModel).ToList();
    }

    [HttpPost("filter")]
    public async Task<ActionResult<IReadOnlyList<PetDto>>> FilterPets(
        [FromBody] SearchPetDto request,
        CancellationToken cancellationToken)
    {
        OwnerId? ownerId = null;

        if (!currentUser.IsStaff)
        {
            var owner = await GetCurrentOwnerAsync(cancellationToken);

            if (owner.IsNone)
            {
                return new List<PetDto>();
            }

            ownerId = owner.Match(x => x.Id, () => OwnerId.Empty());
        }

        var pets = await petQueries.Filter(
            request.MicrochipId,
            request.Name,
            request.Species,
            request.AgeYearsFrom,
            request.AgeYearsTo,
            request.IsVaccinated,
            request.CreatedAtFrom,
            request.CreatedAtTo,
            ownerId,
            cancellationToken);

        return pets.Select(PetDto.FromDomainModel).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PetDetailsDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var pet = await petQueries.GetById(new PetId(id), cancellationToken);

        if (pet.IsNone)
        {
            return new PetNotFoundException(new PetId(id)).ToObjectResult();
        }

        var entity = pet.Match(x => x, () => null!);

        if (!currentUser.IsStaff && !await IsOwnedByCurrentUser(entity, cancellationToken))
        {
            return new PetNotFoundException(new PetId(id)).ToObjectResult();
        }

        return PetDetailsDto.FromDomainModel(entity);
    }

    [HttpPost]
    public async Task<ActionResult<PetDto>> CreatePet(
        [FromBody] CreatePetDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreatePetCommand
        {
            OwnerId = new OwnerId(request.OwnerId),
            CategoryIds = request.CategoryIds,
            Title = request.Title,
            MicrochipId = request.MicrochipId,
            Description = request.Description,
            Name = request.Name,
            Species = request.Species,
            AgeYears = request.AgeYears,
            IsVaccinated = request.IsVaccinated,
            Attributes = request.Attributes ?? PetAttributes.Empty()
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<PetDto>>(
            p => CreatedAtAction(
                nameof(GetById),
                new { id = p.Id.Value },
                PetDto.FromDomainModel(p)),
            e => e.ToObjectResult());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PetDto>> UpdatePet(
        Guid id,
        [FromBody] UpdatePetDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdatePetCommand
        {
            Id = id,
            OwnerId = new OwnerId(request.OwnerId),
            CategoryIds = request.CategoryIds,
            Title = request.Title,
            MicrochipId = request.MicrochipId,
            Description = request.Description,
            Name = request.Name,
            Species = request.Species,
            AgeYears = request.AgeYears,
            IsVaccinated = request.IsVaccinated,
            Attributes = request.Attributes ?? PetAttributes.Empty()
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<PetDto>>(
            p => PetDto.FromDomainModel(p),
            e => e.ToObjectResult());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeletePet(
        Guid id,
        CancellationToken cancellationToken)
    {
        var input = new DeletePetCommand { Id = id };
        var result = await sender.Send(input, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            e => e.ToObjectResult());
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

    private async Task<bool> IsOwnedByCurrentUser(
        Pet pet,
        CancellationToken cancellationToken)
    {
        var owner = await GetCurrentOwnerAsync(cancellationToken);

        return owner.Match(
            x => x.Id == pet.OwnerId,
            () => false);
    }
}
