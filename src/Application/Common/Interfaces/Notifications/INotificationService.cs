using Application.Notifications;

namespace Application.Common.Interfaces.Notifications;

public interface INotificationService
{
    Task SendPetCreatedAsync(
        PetCreatedNotification notification,
        CancellationToken cancellationToken);
}
