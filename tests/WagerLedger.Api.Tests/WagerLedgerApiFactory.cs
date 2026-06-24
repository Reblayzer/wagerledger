using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WagerLedger.Application;
using WagerLedger.Domain;
using WagerLedger.Infrastructure;

namespace WagerLedger.Api.Tests;

/// <summary>
/// Hosts the API for tests with infrastructure swapped for in-process fakes: an
/// in-memory event store, a publisher that projects straight into the read model
/// (standing in for RabbitMQ + the background projector), and a SQLite read model.
/// This exercises the full command→publish→project→query flow with no containers.
/// </summary>
public sealed class WagerLedgerApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public WagerLedgerApiFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Projection:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEventStore>();
            services.AddSingleton<IEventStore, InMemoryEventStore>();

            services.RemoveAll<IEventPublisher>();
            services.AddScoped<IEventPublisher, ProjectingEventPublisher>();

            services.RemoveAll<DbContextOptions<WalletReadModelDbContext>>();
            services.RemoveAll<WalletReadModelDbContext>();
            services.AddDbContext<WalletReadModelDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }

    /// <summary>Test publisher that projects directly into the read model instead of using a broker.</summary>
    private sealed class ProjectingEventPublisher : IEventPublisher
    {
        private readonly IWalletReadModel _readModel;

        public ProjectingEventPublisher(IWalletReadModel readModel)
        {
            _readModel = readModel;
        }

        public async Task PublishAsync(
            Guid playerId,
            IReadOnlyCollection<IWalletEvent> events,
            CancellationToken cancellationToken = default)
        {
            foreach (var @event in events)
            {
                await _readModel.ProjectAsync(playerId, @event, cancellationToken);
            }
        }
    }
}
