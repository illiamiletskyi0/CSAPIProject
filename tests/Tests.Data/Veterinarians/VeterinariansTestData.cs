using Domain.Veterinarians;

namespace Tests.Data.Veterinarians;

public static class VeterinariansTestData
{
    public static Veterinarian FirstTestVeterinarian() => Veterinarian.New(
        VeterinarianId.New(),
        "Dr. John Smith",
        "+380501112233",
        "john.smith@example.com",
        "Kyiv, Clinic Street 1",
        "General practice");

    public static Veterinarian SecondTestVeterinarian() => Veterinarian.New(
        VeterinarianId.New(),
        "Dr. Jane Doe",
        "+380671112233",
        "jane.doe@example.com",
        "Lviv, Clinic Street 2",
        "Surgery");

    public static Veterinarian ThirdTestVeterinarian() => Veterinarian.New(
        VeterinarianId.New(),
        "Dr. Third Vet",
        "+380991112233",
        "third.vet@example.com",
        "Kharkiv, Clinic Street 3",
        null);

    public static Veterinarian LinkedTestVeterinarian() => Veterinarian.New(
        VeterinarianId.New(),
        "Dr. Linked Vet",
        "+380931112233",
        "linked.vet@example.com",
        "Odesa, Clinic Street 3",
        null,
        externalUserId: "vet-1");

    public static Veterinarian OtherLinkedTestVeterinarian() => Veterinarian.New(
        VeterinarianId.New(),
        "Dr. Other Linked Vet",
        "+380501117777",
        "other.linked.vet@example.com",
        "Vinnytsia, Clinic Street 5",
        null,
        externalUserId: "vet-2");

    public static Veterinarian ClaimableTestVeterinarian() => Veterinarian.New(
        VeterinarianId.New(),
        "Dr. Claimable Vet",
        "+380441112233",
        "claimable.vet@example.com",
        "Dnipro, Clinic Street 4",
        null);
}
