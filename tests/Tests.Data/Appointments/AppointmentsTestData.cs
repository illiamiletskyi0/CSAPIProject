using Domain.Appointments;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;

namespace Tests.Data.Appointments;

public record AppointmentsTestData(
    Owner FirstOwner,
    Owner SecondOwner,
    Pet FirstPet,
    Pet SecondPet,
    Veterinarian FirstVeterinarian,
    Veterinarian SecondVeterinarian,
    Appointment FirstAppointment,
    Appointment SecondAppointment,
    Appointment UpdateAppointment,
    Appointment DeleteAppointment)
{
    public static AppointmentsTestData Create()
    {
        var firstOwner = Owner.New(
            OwnerId.New(),
            "Appointment Owner One",
            "+380501112233",
            "appointment.owner.one@example.com",
            "Kyiv",
            null,
            externalUserId: "appointment-owner-1");

        var secondOwner = Owner.New(
            OwnerId.New(),
            "Appointment Owner Two",
            "+380671112233",
            "appointment.owner.two@example.com",
            "Lviv",
            null,
            externalUserId: "appointment-owner-2");

        var firstVeterinarian = Veterinarian.New(
            VeterinarianId.New(),
            "Dr. Appointment One",
            "+380931112233",
            "appointment.vet.one@example.com",
            "Odesa",
            null,
            externalUserId: "appointment-vet-1");

        var secondVeterinarian = Veterinarian.New(
            VeterinarianId.New(),
            "Dr. Appointment Two",
            "+380441112233",
            "appointment.vet.two@example.com",
            "Dnipro",
            null,
            externalUserId: "appointment-vet-2");

        var firstPet = Pet.New(
            PetId.New(),
            "PET-APPOINTMENT-0001",
            firstOwner.Id,
            "910000000000001",
            "First appointment pet",
            "First Appointment Pet",
            Species.Dog,
            3,
            true,
            new PetAttributes("Labrador", 12.5m, null));

        var secondPet = Pet.New(
            PetId.New(),
            "PET-APPOINTMENT-0002",
            secondOwner.Id,
            "910000000000002",
            "Second appointment pet",
            "Second Appointment Pet",
            Species.Cat,
            2,
            false,
            new PetAttributes("British Shorthair", 4.2m, null));

        var baseTime = DateTime.UtcNow.Date.AddDays(2);

        var firstAppointment = Appointment.New(
            AppointmentId.New(),
            firstPet.Id,
            firstVeterinarian.Id,
            baseTime.AddHours(10),
            30,
            "First appointment",
            "Created by test data");

        var secondAppointment = Appointment.New(
            AppointmentId.New(),
            secondPet.Id,
            secondVeterinarian.Id,
            baseTime.AddHours(11),
            30,
            "Second appointment",
            "Created by test data");

        var updateAppointment = Appointment.New(
            AppointmentId.New(),
            firstPet.Id,
            firstVeterinarian.Id,
            baseTime.AddHours(13),
            30,
            "Appointment for update",
            null);

        var deleteAppointment = Appointment.New(
            AppointmentId.New(),
            secondPet.Id,
            secondVeterinarian.Id,
            baseTime.AddHours(14),
            30,
            "Appointment for delete",
            null);

        return new AppointmentsTestData(
            firstOwner,
            secondOwner,
            firstPet,
            secondPet,
            firstVeterinarian,
            secondVeterinarian,
            firstAppointment,
            secondAppointment,
            updateAppointment,
            deleteAppointment);
    }
}
