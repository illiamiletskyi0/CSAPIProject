using System.Collections.Concurrent;
using Application.Common.Interfaces.Notifications;
using Application.Notifications;

namespace Tests.Common;

public class InMemoryNotificationService : INotificationService
{
    private readonly ConcurrentQueue<PetCreatedNotification> _notifications = new();
    private readonly SemaphoreSlim _signal = new(0);

    public IReadOnlyCollection<PetCreatedNotification> Notifications
        => _notifications.ToArray();

    public Task SendPetCreatedAsync(
        PetCreatedNotification notification,
        CancellationToken cancellationToken)
    {
        _notifications.Enqueue(notification);
        _signal.Release();
        return Task.CompletedTask;
    }

    public async Task<PetCreatedNotification> WaitForNotificationAsync(
        TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);

        while (true)
        {
            if (_notifications.TryDequeue(out var notification))
            {
                return notification;
            }

            await _signal.WaitAsync(cts.Token);
        }
    }

    public void Clear()
    {
        while (_notifications.TryDequeue(out _))
        {
        }
    }
}
