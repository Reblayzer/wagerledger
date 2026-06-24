using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WagerLedger.Application;
using WagerLedger.Infrastructure;

namespace WagerLedger.Api;

/// <summary>
/// Background worker that subscribes to wallet events on RabbitMQ and projects
/// each one into the read model. A scope is opened per message so the scoped
/// read-model DbContext is used correctly off the consumer thread.
/// </summary>
public sealed class ReadModelProjectionService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _connectionUri;
    private RabbitMqEventSubscriber? _subscriber;

    public ReadModelProjectionService(IServiceScopeFactory scopeFactory, string connectionUri)
    {
        _scopeFactory = scopeFactory;
        _connectionUri = connectionUri;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _subscriber = new RabbitMqEventSubscriber(
            _connectionUri,
            queueName: "wagerledger.read-model",
            routingKey: "wallet.#",
            onEvent: Project);

        return Task.CompletedTask;
    }

    private void Project(EventEnvelope envelope)
    {
        using var scope = _scopeFactory.CreateScope();
        var readModel = scope.ServiceProvider.GetRequiredService<IWalletReadModel>();
        readModel.ProjectAsync(envelope.PlayerId, envelope.Event).GetAwaiter().GetResult();
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _subscriber?.Dispose();
        return base.StopAsync(cancellationToken);
    }
}
