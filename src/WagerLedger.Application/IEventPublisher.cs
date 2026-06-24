using WagerLedger.Domain;

namespace WagerLedger.Application;

/// <summary>
/// Publishes a wallet's newly committed events to interested consumers (over a
/// message broker). This is the port; adapters (in-memory, RabbitMQ) live in
/// Infrastructure.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(
        Guid playerId,
        IReadOnlyCollection<IWalletEvent> events,
        CancellationToken cancellationToken = default);
}
