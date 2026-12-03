namespace Domain.Owners;

public class Owner
{
    public OwnerId Id { get; private set; } = OwnerId.Empty();
    public string FullName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Owner()
    {
    }

    private Owner(
        OwnerId id,
        string fullName,
        string phone,
        string? email,
        string? address,
        string? notes,
        DateTime createdAt,
        DateTime? updatedAt)
    {
        Id = id;
        FullName = fullName;
        Phone = phone;
        Email = email;
        Address = address;
        Notes = notes;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static Owner New(
        OwnerId id,
        string fullName,
        string phone,
        string? email = null,
        string? address = null,
        string? notes = null)
    {
        Validate(id, fullName, phone, email, address, notes);

        return new Owner(
            id,
            fullName,
            phone,
            email,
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
        Validate(Id, fullName, phone, email, address, notes);

        FullName = fullName;
        Phone = phone;
        Email = email;
        Address = address;
        Notes = notes;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void Validate(
        OwnerId id,
        string fullName,
        string phone,
        string? email,
        string? address,
        string? notes)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Owner id cannot be empty.", nameof(id));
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
    }
}
