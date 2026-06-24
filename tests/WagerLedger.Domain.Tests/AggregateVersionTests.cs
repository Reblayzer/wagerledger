using WagerLedger.Domain;

namespace WagerLedger.Domain.Tests;

public class AggregateVersionTests
{
    [Fact]
    public void New_wallet_is_at_version_minus_one()
    {
        var wallet = Wallet.Create(Guid.NewGuid());

        Assert.Equal(-1, wallet.Version);
    }

    [Fact]
    public void Loaded_wallet_version_reflects_history_length()
    {
        var history = new IWalletEvent[] { new Deposited(100m), new Withdrawn(40m) };

        var wallet = Wallet.Load(Guid.NewGuid(), history);

        Assert.Equal(1, wallet.Version);
    }

    [Fact]
    public void Raising_events_does_not_advance_version_until_committed()
    {
        var wallet = Wallet.Create(Guid.NewGuid());

        wallet.Deposit(100m);

        Assert.Equal(-1, wallet.Version);
        Assert.Single(wallet.UncommittedEvents);
    }

    [Fact]
    public void MarkChangesCommitted_clears_uncommitted_and_advances_version()
    {
        var wallet = Wallet.Load(Guid.NewGuid(), new IWalletEvent[] { new Deposited(100m) });
        wallet.Withdraw(40m);
        wallet.Deposit(10m);

        wallet.MarkChangesCommitted();

        Assert.Empty(wallet.UncommittedEvents);
        Assert.Equal(2, wallet.Version);
    }
}
