using Domain.Owners;
using Domain.PetCategories;
using Domain.Pets;

namespace Tests.Data.Owners;

public record OwnerAccessTestData(
    Owner FirstOwner,
    Owner SecondOwner,
    Owner ClaimableOwner,
    Owner LinkedOwner,
    PetCategory Category,
    Pet FirstPet,
    Pet SecondPet,
    Pet UpdatePet,
    Pet DeletePet)
{
    public static OwnerAccessTestData Create()
    {
        var firstOwner = Owner.New(
            OwnerId.New(),
            "John Client",
            "+380501112233",
            "john.client@example.com",
            "Kyiv",
            null,
            externalUserId: "client-1");

        var secondOwner = Owner.New(
            OwnerId.New(),
            "Jane Other",
            "+380671112233",
            "jane.other@example.com",
            "Lviv",
            null,
            externalUserId: "client-2");

        var claimableOwner = Owner.New(
            OwnerId.New(),
            "Claimable Owner",
            "+380931112233",
            "claim@example.com",
            "Odesa");

        var linkedOwner = Owner.New(
            OwnerId.New(),
            "Linked Owner",
            "+380441112233",
            "linked@example.com",
            "Dnipro",
            null,
            externalUserId: "other-client");

        var category = PetCategory.New(
            PetCategoryId.New(),
            "Owner access category");

        var firstPet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0001",
            firstOwner.Id,
            "900000000000001",
            "First client pet",
            "Fluffy",
            Species.Dog,
            3,
            true,
            new PetAttributes("Labrador", 12.5m, null));

        var secondPet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0002",
            secondOwner.Id,
            "900000000000002",
            "Second client pet",
            "Whiskers",
            Species.Cat,
            2,
            false,
            new PetAttributes("British Shorthair", 4.2m, null));

        var updatePet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0003",
            firstOwner.Id,
            "900000000000007",
            "Pet for update test",
            "Update Pet",
            Species.Dog,
            2,
            true,
            PetAttributes.Empty());

        var deletePet = Pet.New(
            PetId.New(),
            "PET-CLIENT-0004",
            firstOwner.Id,
            "900000000000008",
            "Pet for delete test",
            "Delete Pet",
            Species.Dog,
            2,
            true,
            PetAttributes.Empty());

        return new OwnerAccessTestData(
            firstOwner,
            secondOwner,
            claimableOwner,
            linkedOwner,
            category,
            firstPet,
            secondPet,
            updatePet,
            deletePet);
    }
}
