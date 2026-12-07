using Domain.PetCategories;

namespace Tests.Data.PetCategories;

public static class PetCategoriesTestData
{
    public static readonly PetCategoryId FirstTestCategoryId =
        new(Guid.Parse("20000000-0000-0000-0000-000000000001"));

    public static readonly PetCategoryId SecondTestCategoryId =
        new(Guid.Parse("20000000-0000-0000-0000-000000000002"));

    public static PetCategory FirstTestCategory() => PetCategory.New(
        FirstTestCategoryId,
        "Vaccinated");

    public static PetCategory SecondTestCategory() => PetCategory.New(
        SecondTestCategoryId,
        "Chronic condition");
}
