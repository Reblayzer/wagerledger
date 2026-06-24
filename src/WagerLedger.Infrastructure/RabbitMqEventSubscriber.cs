using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace WagerLedger.Infrastructure;

/// <summary>
/// Subscribes to wallet events on the topic exchange and hands each one, decoded
/// from its envelope, to a callback. The queue is auto-deleting: a consumer like
/// the deposit-limit watcher rebuilds its in-memory state from the stream, so it
/// needs no durable queue of its own.
/// </summary>
public sealed class RabbitMqEventSubscriber : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;

    public RabbitMqEventSubscriber(
        string connectionUri,
        string queueName,
        string routingKey,
        Action<EventEnvelope> onEvent)
    {
        var factory = new ConnectionFactory { Uri = new Uri(connectionUri) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(RabbitMqEventPublisher.ExchangeName, ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(queueName, durable: false, exclusive: false, autoDelete: true);
        _channel.QueueBind(queueName, RabbitMqEventPublisher.ExchangeName, routingKey);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += (_, args) =>
        {
            try
            {
                var envelope = EventEnvelopeSerializer.Deserialize(args.Body.Span);
                onEvent(envelope);
                _channel.BasicAck(args.DeliveryTag, multiple: false);
            }
            catch
            {
                // Drop poison messages rather than requeue them forever.
                _channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
            }
        };

        _channel.BasicConsume(queueName, autoAck: false, consumer);
    }

    public void Dispose()
    {
        _channel.Dispose();
        _connection.Dispose();
    }
}
