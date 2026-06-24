using System.Collections.Concurrent;
using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Infrastructure;

/// <summary>A published event paired with the player whose wallet it came from.</summary>
public sealed record PublishedWalletEvent(Guid PlayerId, IWalletEvent Event);

/// <summary>
/// In-process <see cref="IEventPublisher"/> that records what was published.
/// Useful for unit tests and local development.
/// </summary>
public sealed class InMemoryEventPublisher : IEventPublisher
{
    private readonly ConcurrentQueue<PublishedWalletEvent> _published = new();

    public IReadOnlyList<PublishedWalletEvent> Published => _published.ToArray();

    public Task PublishAsync(
        Guid playerId,
        IReadOnlyCollection<IWalletEvent> events,
        CancellationToken cancellationToken = default)
    {
        foreach (var @event in events)
        {
            _published.Enqueue(new PublishedWalletEvent(playerId, @event));
        }

        return Task.CompletedTask;
    }
}
