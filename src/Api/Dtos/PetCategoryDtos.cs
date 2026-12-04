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

public record CreatePetCategoryDto(string Name);

public record UpdatePetCategoryDto(string Name);
