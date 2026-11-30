using Domain.PetPatients;

namespace Tests.Data.PetPatients;

public static class PetPatientsTestData
{
    public static PetPatient FirstTestPetPatient() => PetPatient.New(
        PetPatientId.New(),
        "111111111111111",
        "Friendly and playful dog",
        "Fluffy",
        Species.Dog,
        3,
        true,
        new PetPatientAttributes("Labrador", 12.5m, null));

    public static PetPatient SecondTestPetPatient() => PetPatient.New(
        PetPatientId.New(),
        "987654321",
        "Calm indoor cat",
        "Whiskers",
        Species.Cat,
        2,
        false,
        new PetPatientAttributes("British Shorthair", 4.2m, "Chicken"));

    public static PetPatient ThirdTestPetPatient() => PetPatient.New(
        PetPatientId.New(),
        "222222222222222",
        "Energetic young dog",
        "Rex",
        Species.Dog,
        5,
        true,
        new PetPatientAttributes("German Shepherd", 28m, null));
}
