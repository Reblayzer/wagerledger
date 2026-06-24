using Microsoft.EntityFrameworkCore;
using WagerLedger.Domain;
using WagerLedger.Infrastructure;

namespace WagerLedger.Integration.Tests;

/// <summary>
/// Exercises the EF Core read model against a real Microsoft SQL Server (see
/// docker-compose.yml): events project into the schema and the balance/statement
/// queries return correctly. Skips gracefully when SQL Server is not reachable.
/// </summary>
public sealed class SqlServerReadModelTests : IAsyncLifetime
{
    private const string ConnectionString =
        "Server=localhost,1433;Database=WagerLedgerReadModel;User Id=sa;" +
        "Password=Your_strong_Pass123;TrustServerCertificate=true;Encrypt=false";

    private bool _available;
    private WalletReadModelDbContext? _db;

    public async Task InitializeAsync()
    {
        try
        {
            var options = new DbContextOptionsBuilder<WalletReadModelDbContext>()
                .UseSqlServer(ConnectionString)
                .Options;
            _db = new WalletReadModelDbContext(options);
            await _db.Database.EnsureCreatedAsync();
            _available = true;
        }
        catch
        {
            _available = false;
        }
    }

    public async Task DisposeAsync()
    {
        if (_db is not null)
        {
            await _db.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Projects_events_and_serves_balance_and_statement()
    {
        Skip.IfNot(_available, "SQL Server not reachable; start it with `docker compose up -d`.");

        var readModel = new EfWalletReadModel(_db!);
        var playerId = Guid.NewGuid();
        var betId = Guid.NewGuid();

        await readModel.ProjectAsync(playerId, new Deposited(200m));
        await readModel.ProjectAsync(playerId, new BetPlaced(betId, 50m));
        await readModel.ProjectAsync(playerId, new BetSettled(betId, 0m)); // lost bet

        var balance = await readModel.GetBalanceAsync(playerId);
        Assert.NotNull(balance);
        Assert.Equal(150m, balance!.Balance);

        var lines = await readModel.GetStatementAsync(playerId);
        Assert.Equal(3, lines.Count);
        Assert.Equal("Deposit", lines[0].Kind);
        Assert.Equal(-50m, lines[1].Amount);
        Assert.Equal(0m, lines[2].Amount);
    }
}
