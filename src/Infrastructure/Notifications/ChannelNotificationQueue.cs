using System.Threading.Channels;
using Application.Common.Interfaces.Notifications;
using Application.Notifications;

namespace Infrastructure.Notifications;

public class ChannelNotificationQueue : INotificationQueue
{
    private readonly Channel<PetCreatedNotification> _channel =
        Channel.CreateBounded<PetCreatedNotification>(
            new BoundedChannelOptions(100)
            {
                FullMode = BoundedChannelFullMode.DropWrite,
                SingleReader = true,
                SingleWriter = false
            });

    public bool TryEnqueue(PetCreatedNotification notification)
    {
        return _channel.Writer.TryWrite(notification);
    }

    public IAsyncEnumerable<PetCreatedNotification> ReadAllAsync(
        CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
