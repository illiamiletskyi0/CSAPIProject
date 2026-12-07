using Domain.MedicalRecords;

namespace Domain.Veterinarians;

public class Veterinarian
{
    public VeterinarianId Id { get; private set; } = VeterinarianId.Empty();
    public string FullName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? ExternalUserId { get; private set; }
    public string? Address { get; private set; }
    public string? Notes { get; private set; }
    public ICollection<MedicalRecord> MedicalRecords { get; private set; } = new List<MedicalRecord>();
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Veterinarian()
    {
    }

    private Veterinarian(
        VeterinarianId id,
        string fullName,
        string phone,
        string? email,
        string? externalUserId,
        string? address,
        string? notes,
        DateTime createdAt,
        DateTime? updatedAt)
    {
        Id = id;
        FullName = fullName;
        Phone = phone;
        Email = email;
        ExternalUserId = externalUserId;
        Address = address;
        Notes = notes;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static Veterinarian New(
        VeterinarianId id,
        string fullName,
        string phone,
        string? email = null,
        string? address = null,
        string? notes = null,
        string? externalUserId = null)
    {
        var normalizedEmail = NormalizeEmail(email);
        Validate(id, fullName, phone, normalizedEmail, address, notes, externalUserId);

        return new Veterinarian(
            id,
            fullName,
            phone,
            normalizedEmail,
            externalUserId,
            address,
            notes,
            DateTime.UtcNow,
            null);
    }

    public void UpdateDetails(
        string fullName,
        string phone,
        string? email = null,
        string? address = null,
        string? notes = null)
    {
        var normalizedEmail = NormalizeEmail(email);
        Validate(Id, fullName, phone, normalizedEmail, address, notes, ExternalUserId);

        FullName = fullName;
        Phone = phone;
        Email = normalizedEmail;
        Address = address;
        Notes = notes;
        UpdatedAt = DateTime.UtcNow;
    }

    public void LinkExternalUser(string externalUserId)
    {
        if (string.IsNullOrWhiteSpace(externalUserId) || externalUserId.Length > 255)
        {
            throw new ArgumentException(
                "External user id must contain between 1 and 255 characters.",
                nameof(externalUserId));
        }

        ExternalUserId = externalUserId;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? NormalizeEmail(string? email)
        => string.IsNullOrWhiteSpace(email)
            ? null
            : email.Trim().ToLowerInvariant();

    private static void Validate(
        VeterinarianId id,
        string fullName,
        string phone,
        string? email,
        string? address,
        string? notes,
        string? externalUserId)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Veterinarian id cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length is < 2 or > 255)
        {
            throw new ArgumentException(
                "Full name must contain between 2 and 255 characters.",
                nameof(fullName));
        }

        if (string.IsNullOrWhiteSpace(phone) || phone.Length is < 5 or > 50)
        {
            throw new ArgumentException(
                "Phone must contain between 5 and 50 characters.",
                nameof(phone));
        }

        if (email is not null && (email.Length > 255 || !email.Contains('@')))
        {
            throw new ArgumentException(
                "Email must be a valid address with at most 255 characters.",
                nameof(email));
        }

        if (address is not null && address.Length > 500)
        {
            throw new ArgumentException(
                "Address must contain at most 500 characters.",
                nameof(address));
        }

        if (notes is not null && notes.Length > 2000)
        {
            throw new ArgumentException(
                "Notes must contain at most 2000 characters.",
                nameof(notes));
        }

        if (externalUserId is not null &&
            (string.IsNullOrWhiteSpace(externalUserId) || externalUserId.Length > 255))
        {
            throw new ArgumentException(
                "External user id must contain between 1 and 255 characters.",
                nameof(externalUserId));
        }
    }
}
