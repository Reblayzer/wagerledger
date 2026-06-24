using System.Collections.Concurrent;
using RabbitMQ.Client;
using WagerLedger.Application;
using WagerLedger.Domain;
using WagerLedger.Infrastructure;

namespace WagerLedger.Integration.Tests;

/// <summary>
/// End-to-end check of the responsible-gaming consumer: deposits published over
/// RabbitMQ drive the deposit-limit watcher, which flags the player once their
/// cumulative deposits exceed the threshold. Skips when the broker is down.
/// </summary>
public class DepositLimitWatcherIntegrationTests : IAsyncLifetime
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
    public async Task Watcher_flags_a_player_whose_deposits_exceed_the_threshold()
    {
        Skip.IfNot(_available, "RabbitMQ not reachable; start it with `docker compose up -d`.");

        var watcher = new DepositLimitWatcher(threshold: 100m);
        var flags = new ConcurrentQueue<PlayerFlagged>();
        var queueName = $"wagerledger.deposit-limit.{Guid.NewGuid():N}";

        using var subscriber = new RabbitMqEventSubscriber(
            ConnectionUri, queueName, routingKey: "wallet.deposited",
            onEvent: envelope =>
            {
                var flag = watcher.Handle(envelope.PlayerId, envelope.Event);
                if (flag is not null)
                {
                    flags.Enqueue(flag);
                }
            });

        var playerId = Guid.NewGuid();
        using (var publisher = new RabbitMqEventPublisher(ConnectionUri))
        {
            await publisher.PublishAsync(playerId, new IWalletEvent[] { new Deposited(60m) });
            await publisher.PublishAsync(playerId, new IWalletEvent[] { new Deposited(60m) });
        }

        PlayerFlagged? flag = null;
        for (var attempt = 0; attempt < 50 && flag is null; attempt++)
        {
            if (!flags.TryDequeue(out flag))
            {
                await Task.Delay(100);
            }
        }

        Assert.NotNull(flag);
        Assert.Equal(playerId, flag!.PlayerId);
        Assert.Equal(120m, flag.CumulativeDeposits);
    }
}
