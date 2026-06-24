using RabbitMQ.Client;
using WagerLedger.Domain;
using WagerLedger.Infrastructure;

namespace WagerLedger.Integration.Tests;

/// <summary>
/// Verifies the RabbitMQ publisher against a real broker (see docker-compose.yml):
/// a published event reaches a queue bound to the exchange and round-trips through
/// the envelope. Skips gracefully when the broker is not reachable.
/// </summary>
public class RabbitMqEventPublisherTests : IAsyncLifetime
{
    private const string ConnectionUri = "amqp://guest:guest@localhost:5672";

    private bool _available;

    public Task InitializeAsync()
    {
        try
        {
            var factory = new ConnectionFactory
            {
                Uri = new Uri(ConnectionUri),
                RequestedConnectionTimeout = TimeSpan.FromSeconds(3),
            };
            using var connection = factory.CreateConnection();
            _available = connection.IsOpen;
        }
        catch
        {
            _available = false;
        }

        return Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [SkippableFact]
    public async Task Publishes_events_that_a_bound_queue_receives()
    {
        Skip.IfNot(_available, "RabbitMQ not reachable; start it with `docker compose up -d`.");

        var factory = new ConnectionFactory { Uri = new Uri(ConnectionUri) };
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();
        channel.ExchangeDeclare(RabbitMqEventPublisher.ExchangeName, ExchangeType.Topic, durable: true);
        var queue = channel.QueueDeclare(queue: "", durable: false, exclusive: true, autoDelete: true).QueueName;
        channel.QueueBind(queue, RabbitMqEventPublisher.ExchangeName, "wallet.#");

        var playerId = Guid.NewGuid();
        using (var publisher = new RabbitMqEventPublisher(ConnectionUri))
        {
            await publisher.PublishAsync(playerId, new IWalletEvent[] { new Deposited(100m) });
        }

        BasicGetResult? message = null;
        for (var attempt = 0; attempt < 50 && message is null; attempt++)
        {
            message = channel.BasicGet(queue, autoAck: true);
            if (message is null)
            {
                await Task.Delay(100);
            }
        }

        Assert.NotNull(message);
        var envelope = EventEnvelopeSerializer.Deserialize(message!.Body.Span);
        Assert.Equal(playerId, envelope.PlayerId);
        Assert.Equal(100m, Assert.IsType<Deposited>(envelope.Event).Amount);
    }
}
