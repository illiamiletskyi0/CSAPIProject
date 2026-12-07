using Domain.MedicalRecords;
using Domain.Pets;
using Domain.Veterinarians;

namespace Domain.Appointments;

public class Appointment
{
    public AppointmentId Id { get; private set; } = AppointmentId.Empty();
    public PetId PetId { get; private set; } = PetId.Empty();
    public Pet? Pet { get; private set; }
    public VeterinarianId VeterinarianId { get; private set; } = VeterinarianId.Empty();
    public Veterinarian? Veterinarian { get; private set; }
    public DateTime ScheduledAt { get; private set; }
    public int DurationMinutes { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public ICollection<MedicalRecord> MedicalRecords { get; private set; } = new List<MedicalRecord>();
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime EndsAt => ScheduledAt.AddMinutes(DurationMinutes);

    private Appointment()
    {
    }

    private Appointment(
        AppointmentId id,
        PetId petId,
        VeterinarianId veterinarianId,
        DateTime scheduledAt,
        int durationMinutes,
        AppointmentStatus status,
        string reason,
        string? notes,
        DateTime createdAt,
        DateTime? updatedAt)
    {
        Id = id;
        PetId = petId;
        VeterinarianId = veterinarianId;
        ScheduledAt = scheduledAt;
        DurationMinutes = durationMinutes;
        Status = status;
        Reason = reason;
        Notes = notes;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static Appointment New(
        AppointmentId id,
        PetId petId,
        VeterinarianId veterinarianId,
        DateTime scheduledAt,
        int durationMinutes,
        string reason,
        string? notes = null)
    {
        var normalizedScheduledAt = NormalizeUtc(scheduledAt);
        Validate(id, petId, veterinarianId, normalizedScheduledAt, durationMinutes, reason, notes);

        return new Appointment(
            id,
            petId,
            veterinarianId,
            normalizedScheduledAt,
            durationMinutes,
            AppointmentStatus.Scheduled,
            reason,
            notes,
            DateTime.UtcNow,
            null);
    }

    public void UpdateDetails(
        PetId petId,
        VeterinarianId veterinarianId,
        DateTime scheduledAt,
        int durationMinutes,
        string reason,
        string? notes = null)
    {
        var normalizedScheduledAt = NormalizeUtc(scheduledAt);
        Validate(Id, petId, veterinarianId, normalizedScheduledAt, durationMinutes, reason, notes);

        PetId = petId;
        VeterinarianId = veterinarianId;
        ScheduledAt = normalizedScheduledAt;
        DurationMinutes = durationMinutes;
        Reason = reason;
        Notes = notes;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeStatus(AppointmentStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentException("Appointment status is not defined.", nameof(status));
        }

        Status = status;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool Overlaps(DateTime start, DateTime end)
    {
        var normalizedStart = NormalizeUtc(start);
        var normalizedEnd = NormalizeUtc(end);

        return ScheduledAt < normalizedEnd && EndsAt > normalizedStart;
    }

    private static DateTime NormalizeUtc(DateTime value)
        => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private static void Validate(
        AppointmentId id,
        PetId petId,
        VeterinarianId veterinarianId,
        DateTime scheduledAt,
        int durationMinutes,
        string reason,
        string? notes)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Appointment id cannot be empty.", nameof(id));
        }

        if (petId.Value == Guid.Empty)
        {
            throw new ArgumentException("Pet id cannot be empty.", nameof(petId));
        }

        if (veterinarianId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "Veterinarian id cannot be empty.",
                nameof(veterinarianId));
        }

        if (scheduledAt == default)
        {
            throw new ArgumentException(
                "Scheduled time must be specified.",
                nameof(scheduledAt));
        }

        if (durationMinutes is < 15 or > 480)
        {
            throw new ArgumentOutOfRangeException(
                nameof(durationMinutes),
                durationMinutes,
                "Duration must be between 15 and 480 minutes.");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Length is < 3 or > 500)
        {
            throw new ArgumentException(
                "Reason must contain between 3 and 500 characters.",
                nameof(reason));
        }

        if (notes is not null && notes.Length > 2000)
        {
            throw new ArgumentException(
                "Notes must contain at most 2000 characters.",
                nameof(notes));
        }
    }
}
