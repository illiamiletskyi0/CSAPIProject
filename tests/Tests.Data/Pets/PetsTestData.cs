using Domain.Pets;
using Tests.Data.Owners;

namespace Tests.Data.Pets;

public static class PetsTestData
{
    public static Pet FirstTestPet() => Pet.New(
        PetId.New(),
        "PET-TEST-0001",
        OwnersTestData.FirstTestOwnerId,
        "111111111111111",
        "Friendly and playful dog",
        "Fluffy",
        Species.Dog,
        3,
        true,
        new PetAttributes("Labrador", 12.5m, null));

    public static Pet SecondTestPet() => Pet.New(
        PetId.New(),
        "PET-TEST-0002",
        OwnersTestData.FirstTestOwnerId,
        "987654321",
        "Calm indoor cat",
        "Whiskers",
        Species.Cat,
        2,
        false,
        new PetAttributes("British Shorthair", 4.2m, "Chicken"));

    public static Pet ThirdTestPet() => Pet.New(
        PetId.New(),
        "PET-TEST-0003",
        OwnersTestData.FirstTestOwnerId,
        "222222222222222",
        "Energetic young dog",
        "Rex",
        Species.Dog,
        5,
        true,
        new PetAttributes("German Shepherd", 28m, null));
}
