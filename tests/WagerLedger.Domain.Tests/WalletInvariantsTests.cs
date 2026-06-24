using WagerLedger.Domain;

namespace WagerLedger.Domain.Tests;

public class WalletInvariantsTests
{
    [Fact]
    public void Withdraw_more_than_balance_is_rejected()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(50m);

        Assert.Throws<InsufficientFundsException>(() => wallet.Withdraw(80m));
        Assert.Equal(50m, wallet.Balance);
        Assert.Single(wallet.UncommittedEvents);
    }

    [Fact]
    public void PlaceBet_with_stake_over_balance_is_rejected()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(20m);

        Assert.Throws<InsufficientFundsException>(() => wallet.PlaceBet(Guid.NewGuid(), 50m));
        Assert.Equal(20m, wallet.Balance);
        Assert.Single(wallet.UncommittedEvents);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Deposit_of_non_positive_amount_is_rejected(decimal amount)
    {
        var wallet = Wallet.Create(Guid.NewGuid());

        Assert.Throws<InvalidAmountException>(() => wallet.Deposit(amount));
        Assert.Equal(0m, wallet.Balance);
        Assert.Empty(wallet.UncommittedEvents);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Withdraw_of_non_positive_amount_is_rejected(decimal amount)
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);

        Assert.Throws<InvalidAmountException>(() => wallet.Withdraw(amount));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void PlaceBet_with_non_positive_stake_is_rejected(decimal stake)
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);

        Assert.Throws<InvalidAmountException>(() => wallet.PlaceBet(Guid.NewGuid(), stake));
    }

    [Fact]
    public void SettleBet_with_negative_payout_is_rejected()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);
        var betId = Guid.NewGuid();
        wallet.PlaceBet(betId, 40m);

        Assert.Throws<InvalidAmountException>(() => wallet.SettleBet(betId, -1m));
    }

    [Fact]
    public void SettleBet_with_zero_payout_is_allowed_for_a_lost_bet()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.Deposit(100m);
        var betId = Guid.NewGuid();
        wallet.PlaceBet(betId, 40m);

        wallet.SettleBet(betId, 0m);

        Assert.Equal(60m, wallet.Balance);
    }
}
