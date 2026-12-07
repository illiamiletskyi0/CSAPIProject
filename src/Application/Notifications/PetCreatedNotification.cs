namespace Application.Notifications;

public record PetCreatedNotification(
    Guid PetId,
    Guid OwnerId,
    string? OwnerEmail,
    string? OwnerFullName,
    string PetTitle,
    string PetName,
    DateTime CreatedAt);
