using WagerLedger.Application;
using WagerLedger.Domain;
using WagerLedger.Infrastructure;

namespace WagerLedger.Application.Tests;

public class WalletRepositoryTests
{
    [Fact]
    public async Task Saves_and_reloads_a_wallet_by_replay()
    {
        var repo = new WalletRepository(new InMemoryEventStore());
        var playerId = Guid.NewGuid();

        var wallet = Wallet.Create(playerId);
        wallet.Deposit(100m);
        wallet.Withdraw(30m);
        await repo.SaveAsync(wallet);

        var reloaded = await repo.LoadAsync(playerId);

        Assert.Equal(70m, reloaded.Balance);
        Assert.Equal(1, reloaded.Version);
    }

    [Fact]
    public async Task Save_marks_changes_committed()
    {
        var repo = new WalletRepository(new InMemoryEventStore());
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);

        await repo.SaveAsync(wallet);

        Assert.Empty(wallet.UncommittedEvents);
        Assert.Equal(0, wallet.Version);
    }

    [Fact]
    public async Task Loading_an_unknown_player_returns_an_empty_wallet()
    {
        var repo = new WalletRepository(new InMemoryEventStore());

        var wallet = await repo.LoadAsync(Guid.NewGuid());

        Assert.Equal(0m, wallet.Balance);
        Assert.Equal(-1, wallet.Version);
    }

    [Fact]
    public async Task Concurrent_save_of_the_same_wallet_throws()
    {
        var repo = new WalletRepository(new InMemoryEventStore());
        var playerId = Guid.NewGuid();
        var initial = Wallet.Create(playerId);
        initial.Deposit(100m);
        await repo.SaveAsync(initial);

        var a = await repo.LoadAsync(playerId);
        var b = await repo.LoadAsync(playerId);
        a.Withdraw(10m);
        b.Withdraw(20m);

        await repo.SaveAsync(a);

        await Assert.ThrowsAsync<ConcurrencyException>(() => repo.SaveAsync(b));
    }
}
