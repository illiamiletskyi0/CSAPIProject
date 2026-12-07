using Domain.Appointments;
using Domain.Pets;
using Domain.Veterinarians;

namespace Domain.MedicalRecords;

public class MedicalRecord
{
    public MedicalRecordId Id { get; private set; } = MedicalRecordId.Empty();
    public PetId PetId { get; private set; } = PetId.Empty();
    public Pet? Pet { get; private set; }
    public AppointmentId? AppointmentId { get; private set; }
    public Appointment? Appointment { get; private set; }
    public VeterinarianId VeterinarianId { get; private set; } = VeterinarianId.Empty();
    public Veterinarian? Veterinarian { get; private set; }
    public MedicalRecordType Type { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime RecordedAt { get; private set; }
    public DateTime? NextDueAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private MedicalRecord()
    {
    }

    private MedicalRecord(
        MedicalRecordId id,
        PetId petId,
        AppointmentId? appointmentId,
        VeterinarianId veterinarianId,
        MedicalRecordType type,
        string title,
        string description,
        DateTime recordedAt,
        DateTime? nextDueAt,
        DateTime createdAt,
        DateTime? updatedAt)
    {
        Id = id;
        PetId = petId;
        AppointmentId = appointmentId;
        VeterinarianId = veterinarianId;
        Type = type;
        Title = title;
        Description = description;
        RecordedAt = recordedAt;
        NextDueAt = nextDueAt;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static MedicalRecord New(
        MedicalRecordId id,
        PetId petId,
        AppointmentId? appointmentId,
        VeterinarianId veterinarianId,
        MedicalRecordType type,
        string title,
        string description,
        DateTime recordedAt,
        DateTime? nextDueAt = null)
    {
        var normalizedRecordedAt = NormalizeUtc(recordedAt);
        var normalizedNextDueAt = nextDueAt is null
            ? (DateTime?)null
            : NormalizeUtc(nextDueAt.Value);

        Validate(
            id,
            petId,
            appointmentId,
            veterinarianId,
            type,
            title,
            description,
            normalizedRecordedAt,
            normalizedNextDueAt);

        return new MedicalRecord(
            id,
            petId,
            appointmentId,
            veterinarianId,
            type,
            title,
            description,
            normalizedRecordedAt,
            normalizedNextDueAt,
            DateTime.UtcNow,
            null);
    }

    public void UpdateDetails(
        MedicalRecordType type,
        string title,
        string description,
        DateTime recordedAt,
        DateTime? nextDueAt = null)
    {
        var normalizedRecordedAt = NormalizeUtc(recordedAt);
        var normalizedNextDueAt = nextDueAt is null
            ? (DateTime?)null
            : NormalizeUtc(nextDueAt.Value);

        Validate(
            Id,
            PetId,
            AppointmentId,
            VeterinarianId,
            type,
            title,
            description,
            normalizedRecordedAt,
            normalizedNextDueAt);

        Type = type;
        Title = title;
        Description = description;
        RecordedAt = normalizedRecordedAt;
        NextDueAt = normalizedNextDueAt;
        UpdatedAt = DateTime.UtcNow;
    }

    private static DateTime NormalizeUtc(DateTime value)
        => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private static void Validate(
        MedicalRecordId id,
        PetId petId,
        AppointmentId? appointmentId,
        VeterinarianId veterinarianId,
        MedicalRecordType type,
        string title,
        string description,
        DateTime recordedAt,
        DateTime? nextDueAt)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Medical record id cannot be empty.", nameof(id));
        }

        if (petId.Value == Guid.Empty)
        {
            throw new ArgumentException("Pet id cannot be empty.", nameof(petId));
        }

        if (appointmentId is not null && appointmentId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "Appointment id cannot be empty.",
                nameof(appointmentId));
        }

        if (veterinarianId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "Veterinarian id cannot be empty.",
                nameof(veterinarianId));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException(
                "Medical record type is not defined.",
                nameof(type));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length is < 3 or > 255)
        {
            throw new ArgumentException(
                "Title must contain between 3 and 255 characters.",
                nameof(title));
        }

        if (string.IsNullOrWhiteSpace(description) ||
            description.Length is < 3 or > 2000)
        {
            throw new ArgumentException(
                "Description must contain between 3 and 2000 characters.",
                nameof(description));
        }

        if (recordedAt == default)
        {
            throw new ArgumentException(
                "Recorded time must be specified.",
                nameof(recordedAt));
        }

        if (nextDueAt is not null && nextDueAt <= recordedAt)
        {
            throw new ArgumentException(
                "Next due time must be after the recorded time.",
                nameof(nextDueAt));
        }
    }
}
