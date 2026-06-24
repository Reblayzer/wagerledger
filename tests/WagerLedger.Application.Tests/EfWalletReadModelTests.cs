using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WagerLedger.Domain;
using WagerLedger.Infrastructure;

namespace WagerLedger.Application.Tests;

public sealed class EfWalletReadModelTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly WalletReadModelDbContext _db;
    private readonly EfWalletReadModel _readModel;

    public EfWalletReadModelTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<WalletReadModelDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new WalletReadModelDbContext(options);
        _db.Database.EnsureCreated();
        _readModel = new EfWalletReadModel(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Projects_balance_from_events()
    {
        var playerId = Guid.NewGuid();

        await _readModel.ProjectAsync(playerId, new Deposited(100m));
        await _readModel.ProjectAsync(playerId, new Withdrawn(30m));

        var balance = await _readModel.GetBalanceAsync(playerId);
        Assert.NotNull(balance);
        Assert.Equal(70m, balance!.Balance);
    }

    [Fact]
    public async Task Builds_a_signed_statement_in_order()
    {
        var playerId = Guid.NewGuid();
        var betId = Guid.NewGuid();

        await _readModel.ProjectAsync(playerId, new Deposited(100m));
        await _readModel.ProjectAsync(playerId, new BetPlaced(betId, 40m));
        await _readModel.ProjectAsync(playerId, new BetSettled(betId, 90m));

        var lines = await _readModel.GetStatementAsync(playerId);

        Assert.Equal(3, lines.Count);
        Assert.Equal("Deposit", lines[0].Kind);
        Assert.Equal(100m, lines[0].Amount);
        Assert.Equal("BetPlaced", lines[1].Kind);
        Assert.Equal(-40m, lines[1].Amount);
        Assert.Equal("BetSettled", lines[2].Kind);
        Assert.Equal(90m, lines[2].Amount);
    }

    [Fact]
    public async Task An_unknown_player_has_no_balance()
    {
        Assert.Null(await _readModel.GetBalanceAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DepositLimitSet_changes_neither_balance_nor_statement()
    {
        var playerId = Guid.NewGuid();

        await _readModel.ProjectAsync(playerId, new DepositLimitSet(500m));
        await _readModel.ProjectAsync(playerId, new Deposited(100m));

        var balance = await _readModel.GetBalanceAsync(playerId);
        Assert.Equal(100m, balance!.Balance);
        Assert.Single(await _readModel.GetStatementAsync(playerId));
    }
}
