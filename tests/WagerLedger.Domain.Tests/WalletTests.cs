using WagerLedger.Domain;

namespace WagerLedger.Domain.Tests;

public class WalletTests
{
    [Fact]
    public void New_wallet_has_zero_balance()
    {
        var wallet = Wallet.Create(Guid.NewGuid());

        Assert.Equal(0m, wallet.Balance);
    }

    [Fact]
    public void Deposit_increases_balance()
    {
        var wallet = Wallet.Create(Guid.NewGuid());

        wallet.Deposit(100m);

        Assert.Equal(100m, wallet.Balance);
    }

    [Fact]
    public void Deposit_records_a_Deposited_event()
    {
        var wallet = Wallet.Create(Guid.NewGuid());

        wallet.Deposit(100m);

        var evt = Assert.Single(wallet.UncommittedEvents);
        var deposited = Assert.IsType<Deposited>(evt);
        Assert.Equal(100m, deposited.Amount);
    }

    [Fact]
    public void Load_replays_history_to_rebuild_balance()
    {
        var playerId = Guid.NewGuid();
        var history = new IWalletEvent[] { new Deposited(100m), new Deposited(50m) };

        var wallet = Wallet.Load(playerId, history);

        Assert.Equal(150m, wallet.Balance);
        Assert.Empty(wallet.UncommittedEvents);
    }

    [Fact]
    public void Withdraw_decreases_balance_and_records_event()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);

        wallet.Withdraw(30m);

        Assert.Equal(70m, wallet.Balance);
        var withdrawn = Assert.IsType<Withdrawn>(wallet.UncommittedEvents.Last());
        Assert.Equal(30m, withdrawn.Amount);
    }

    [Fact]
    public void PlaceBet_deducts_stake_and_records_event()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);
        var betId = Guid.NewGuid();

        wallet.PlaceBet(betId, 40m);

        Assert.Equal(60m, wallet.Balance);
        var placed = Assert.IsType<BetPlaced>(wallet.UncommittedEvents.Last());
        Assert.Equal(betId, placed.BetId);
        Assert.Equal(40m, placed.Stake);
    }

    [Fact]
    public void SettleBet_credits_payout_and_records_event()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);
        var betId = Guid.NewGuid();
        wallet.PlaceBet(betId, 40m);

        wallet.SettleBet(betId, 90m);

        Assert.Equal(150m, wallet.Balance);
        var settled = Assert.IsType<BetSettled>(wallet.UncommittedEvents.Last());
        Assert.Equal(betId, settled.BetId);
        Assert.Equal(90m, settled.Payout);
    }
}
