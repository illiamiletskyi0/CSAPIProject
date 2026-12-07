using Domain.Appointments;
using Domain.MedicalRecords;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;

namespace Tests.Data.MedicalRecords;

public record MedicalRecordsTestData(
    Owner FirstOwner,
    Owner SecondOwner,
    Pet FirstPet,
    Pet SecondPet,
    Veterinarian FirstVeterinarian,
    Veterinarian SecondVeterinarian,
    Appointment FirstAppointment,
    Appointment SecondAppointment,
    Appointment OtherVeterinarianAppointment,
    MedicalRecord FirstRecord,
    MedicalRecord SecondRecord,
    MedicalRecord ThirdRecord)
{
    public static MedicalRecordsTestData Create()
    {
        var firstOwner = Owner.New(
            OwnerId.New(),
            "Medical Owner One",
            "+380501110001",
            "medical.owner.one@example.com",
            "Kyiv",
            null,
            externalUserId: "medical-owner-1");

        var secondOwner = Owner.New(
            OwnerId.New(),
            "Medical Owner Two",
            "+380501110002",
            "medical.owner.two@example.com",
            "Lviv",
            null,
            externalUserId: "medical-owner-2");

        var firstVeterinarian = Veterinarian.New(
            VeterinarianId.New(),
            "Dr. Medical One",
            "+380671110001",
            "medical.vet.one@example.com",
            "Odesa",
            null,
            externalUserId: "medical-vet-1");

        var secondVeterinarian = Veterinarian.New(
            VeterinarianId.New(),
            "Dr. Medical Two",
            "+380671110002",
            "medical.vet.two@example.com",
            "Dnipro",
            null,
            externalUserId: "medical-vet-2");

        var firstPet = Pet.New(
            PetId.New(),
            "PET-MEDICAL-0001",
            firstOwner.Id,
            "920000000000001",
            "First medical pet",
            "Medical Fluffy",
            Species.Dog,
            4,
            new PetAttributes("Labrador", 14.5m, null));

        var secondPet = Pet.New(
            PetId.New(),
            "PET-MEDICAL-0002",
            secondOwner.Id,
            "920000000000002",
            "Second medical pet",
            "Medical Whiskers",
            Species.Cat,
            3,
            new PetAttributes("British Shorthair", 4.8m, null));

        var baseTime = DateTime.UtcNow.Date;

        var firstAppointment = Appointment.New(
            AppointmentId.New(),
            firstPet.Id,
            firstVeterinarian.Id,
            baseTime.AddDays(1).AddHours(10),
            30,
            "Vaccination appointment",
            "Annual vaccination");

        var secondAppointment = Appointment.New(
            AppointmentId.New(),
            secondPet.Id,
            secondVeterinarian.Id,
            baseTime.AddDays(1).AddHours(11),
            30,
            "General checkup",
            null);

        var otherVeterinarianAppointment = Appointment.New(
            AppointmentId.New(),
            firstPet.Id,
            secondVeterinarian.Id,
            baseTime.AddDays(2).AddHours(10),
            30,
            "Second opinion",
            null);

        var firstRecord = MedicalRecord.New(
            MedicalRecordId.New(),
            firstPet.Id,
            firstAppointment.Id,
            firstVeterinarian.Id,
            MedicalRecordType.Vaccination,
            "Annual vaccination",
            "Rabies and distemper booster.",
            baseTime.AddDays(-10).AddHours(9),
            baseTime.AddDays(355));

        var secondRecord = MedicalRecord.New(
            MedicalRecordId.New(),
            firstPet.Id,
            null,
            firstVeterinarian.Id,
            MedicalRecordType.Diagnosis,
            "Ear infection",
            "Otitis externa, prescribed ear drops.",
            baseTime.AddDays(-5).AddHours(9),
            null);

        var thirdRecord = MedicalRecord.New(
            MedicalRecordId.New(),
            secondPet.Id,
            secondAppointment.Id,
            secondVeterinarian.Id,
            MedicalRecordType.General,
            "General checkup",
            "Routine examination, no findings.",
            baseTime.AddDays(-2).AddHours(9),
            null);

        return new MedicalRecordsTestData(
            firstOwner,
            secondOwner,
            firstPet,
            secondPet,
            firstVeterinarian,
            secondVeterinarian,
            firstAppointment,
            secondAppointment,
            otherVeterinarianAppointment,
            firstRecord,
            secondRecord,
            thirdRecord);
    }
}
