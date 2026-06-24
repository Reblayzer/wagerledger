using RabbitMQ.Client;
using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Infrastructure;

/// <summary>
/// Publishes wallet events to a durable RabbitMQ topic exchange, one message per
/// event, routed by event type (e.g. <c>wallet.deposited</c>). Independent
/// consumers bind their own queues without coupling to the write side.
/// </summary>
public sealed class RabbitMqEventPublisher : IEventPublisher, IDisposable
{
    public const string ExchangeName = "wagerledger.events";

    private readonly IConnection _connection;
    private readonly IModel _channel;

    public RabbitMqEventPublisher(string connectionUri)
    {
        var factory = new ConnectionFactory { Uri = new Uri(connectionUri) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true);
    }

    public Task PublishAsync(
        Guid playerId,
        IReadOnlyCollection<IWalletEvent> events,
        CancellationToken cancellationToken = default)
    {
        foreach (var @event in events)
        {
            var body = EventEnvelopeSerializer.Serialize(playerId, @event);
            var properties = _channel.CreateBasicProperties();
            properties.ContentType = "application/json";
            properties.DeliveryMode = 2; // persistent

            _channel.BasicPublish(
                ExchangeName,
                EventEnvelopeSerializer.RoutingKey(@event),
                properties,
                body);
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _channel.Dispose();
        _connection.Dispose();
    }
}
