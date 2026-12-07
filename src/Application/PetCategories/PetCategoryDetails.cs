using Domain.PetCategories;
using Domain.Pets;

namespace Application.PetCategories;

public record PetCategoryDetails(PetCategory Category, IReadOnlyList<Pet> Pets);
