using Domain.Pets;

namespace Domain.Attachments;

public class Attachment
{
    public AttachmentId Id { get; private set; } = AttachmentId.Empty();
    public PetId PetId { get; private set; } = PetId.Empty();
    public Pet? Pet { get; private set; }
    public string OriginalName { get; private set; } = string.Empty;
    public string StoragePath { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Attachment()
    {
    }

    private Attachment(
        AttachmentId id,
        PetId petId,
        string originalName,
        string storagePath,
        string contentType,
        long sizeBytes,
        DateTime createdAt)
    {
        Id = id;
        PetId = petId;
        OriginalName = originalName;
        StoragePath = storagePath;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        CreatedAt = createdAt;
    }

    public static Attachment New(
        AttachmentId id,
        PetId petId,
        string originalName,
        string storagePath,
        string contentType,
        long sizeBytes)
    {
        Validate(id, petId, originalName, storagePath, contentType, sizeBytes);

        return new Attachment(
            id,
            petId,
            originalName,
            storagePath,
            contentType,
            sizeBytes,
            DateTime.UtcNow);
    }

    private static void Validate(
        AttachmentId id,
        PetId petId,
        string originalName,
        string storagePath,
        string contentType,
        long sizeBytes)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Attachment id cannot be empty.", nameof(id));
        }

        if (petId.Value == Guid.Empty)
        {
            throw new ArgumentException("Pet id cannot be empty.", nameof(petId));
        }

        if (string.IsNullOrWhiteSpace(originalName) || originalName.Length > 255)
        {
            throw new ArgumentException(
                "Original name must contain between 1 and 255 characters.",
                nameof(originalName));
        }

        if (string.IsNullOrWhiteSpace(storagePath) || storagePath.Length > 500)
        {
            throw new ArgumentException(
                "Storage path must contain between 1 and 500 characters.",
                nameof(storagePath));
        }

        if (
            string.IsNullOrWhiteSpace(contentType) ||
            contentType.Length > 100 ||
            !contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Content type must start with image/ and contain at most 100 characters.",
                nameof(contentType));
        }

        if (sizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sizeBytes),
                sizeBytes,
                "Size in bytes must be greater than zero.");
        }
    }
}
