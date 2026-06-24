using WagerLedger.Application;
using WagerLedger.Domain;
using WagerLedger.Infrastructure;

namespace WagerLedger.Application.Tests;

public class WalletServiceTests
{
    private static (WalletService service, WalletRepository repo, InMemoryEventPublisher publisher) NewService()
    {
        var repo = new WalletRepository(new InMemoryEventStore());
        var publisher = new InMemoryEventPublisher();
        return (new WalletService(repo, publisher), repo, publisher);
    }

    [Fact]
    public async Task Deposit_persists_and_publishes_the_event()
    {
        var (service, repo, publisher) = NewService();
        var playerId = Guid.NewGuid();

        var balance = await service.DepositAsync(playerId, 100m);

        Assert.Equal(100m, balance);
        Assert.Equal(100m, (await repo.LoadAsync(playerId)).Balance);

        var published = Assert.Single(publisher.Published);
        Assert.Equal(playerId, published.PlayerId);
        Assert.Equal(100m, Assert.IsType<Deposited>(published.Event).Amount);
    }

    [Fact]
    public async Task Commands_accumulate_across_calls()
    {
        var (service, repo, publisher) = NewService();
        var playerId = Guid.NewGuid();

        await service.DepositAsync(playerId, 100m);
        var balance = await service.WithdrawAsync(playerId, 30m);

        Assert.Equal(70m, balance);
        Assert.Equal(70m, (await repo.LoadAsync(playerId)).Balance);
        Assert.Equal(2, publisher.Published.Count);
        Assert.IsType<Withdrawn>(publisher.Published[^1].Event);
    }

    [Fact]
    public async Task A_rejected_command_neither_persists_nor_publishes()
    {
        var (service, repo, publisher) = NewService();
        var playerId = Guid.NewGuid();
        await service.DepositAsync(playerId, 50m);

        await Assert.ThrowsAsync<InsufficientFundsException>(() => service.WithdrawAsync(playerId, 80m));

        Assert.Equal(50m, (await repo.LoadAsync(playerId)).Balance);
        Assert.Single(publisher.Published);
    }
}
