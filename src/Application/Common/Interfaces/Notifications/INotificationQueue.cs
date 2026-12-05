using Application.Notifications;

namespace Application.Common.Interfaces.Notifications;

public interface INotificationQueue
{
    bool TryEnqueue(PetCreatedNotification notification);
    IAsyncEnumerable<PetCreatedNotification> ReadAllAsync(CancellationToken cancellationToken);
}
