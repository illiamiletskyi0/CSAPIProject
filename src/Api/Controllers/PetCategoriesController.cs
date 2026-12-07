using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.PetCategories.Commands;
using Application.PetCategories.Exceptions;
using Domain.PetCategories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[Route("pet-categories")]
[ApiController]
public class PetCategoriesController(
    ISender sender,
    IPetCategoryQueries categoryQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PetCategoryDto>>> GetCategories(
        [FromQuery] SearchPetCategoryDto request,
        CancellationToken cancellationToken)
    {
        var categories = await categoryQueries.GetAll(
            request.Name,
            request.CreatedAtFrom,
            request.CreatedAtTo,
            cancellationToken);

        return categories.Select(PetCategoryDto.FromDomainModel).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PetCategoryDetailsDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var category = await categoryQueries.GetDetails(
            new PetCategoryId(id),
            cancellationToken);

        return category.Match<ActionResult<PetCategoryDetailsDto>>(
            details => PetCategoryDetailsDto.FromDomainModel(details),
            () => new PetCategoryNotFoundException(
                new PetCategoryId(id)).ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost]
    public async Task<ActionResult<PetCategoryDto>> CreateCategory(
        [FromBody] CreatePetCategoryDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreatePetCategoryCommand { Name = request.Name };
        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<PetCategoryDto>>(
            c => CreatedAtAction(
                nameof(GetById),
                new { id = c.Id.Value },
                PetCategoryDto.FromDomainModel(c)),
            e => e.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PetCategoryDto>> UpdateCategory(
        Guid id,
        [FromBody] UpdatePetCategoryDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdatePetCategoryCommand
        {
            Id = id,
            Name = request.Name
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<PetCategoryDto>>(
            c => PetCategoryDto.FromDomainModel(c),
            e => e.ToObjectResult());
    }

    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCategory(
        Guid id,
        CancellationToken cancellationToken)
    {
        var input = new DeletePetCategoryCommand { Id = id };
        var result = await sender.Send(input, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            e => e.ToObjectResult());
    }
}
