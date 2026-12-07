using Application.PetCategories;
using Domain.PetCategories;

namespace Api.Dtos;

public record PetCategoryDto(
    Guid Id,
    string Name,
    DateTime CreatedAt)
{
    public static PetCategoryDto FromDomainModel(PetCategory category)
        => new(category.Id.Value, category.Name, category.CreatedAt);
}

public record PetCategoryDetailsDto(
    Guid Id,
    string Name,
    DateTime CreatedAt,
    IReadOnlyList<PetSummaryDto> Pets)
{
    public static PetCategoryDetailsDto FromDomainModel(PetCategoryDetails details)
        => new(
            details.Category.Id.Value,
            details.Category.Name,
            details.Category.CreatedAt,
            details.Pets.Select(PetSummaryDto.FromDomainModel).ToList());
}

public record SearchPetCategoryDto(
    string? Name = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null);

public record CreatePetCategoryDto(string Name);

public record UpdatePetCategoryDto(string Name);
