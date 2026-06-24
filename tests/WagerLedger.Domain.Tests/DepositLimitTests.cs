using WagerLedger.Domain;

namespace WagerLedger.Domain.Tests;

public class DepositLimitTests
{
    [Fact]
    public void Deposit_that_exceeds_the_configured_limit_is_rejected()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.SetDepositLimit(100m);
        wallet.Deposit(80m);

        Assert.Throws<DepositLimitExceededException>(() => wallet.Deposit(30m));
        Assert.Equal(80m, wallet.Balance);
    }

    [Fact]
    public void Deposits_up_to_the_limit_are_allowed()
    {
        var wallet = Wallet.Create(Guid.NewGuid());
        wallet.SetDepositLimit(100m);

        wallet.Deposit(60m);
        wallet.Deposit(40m);

        Assert.Equal(100m, wallet.Balance);
    }

    [Fact]
    public void Without_a_limit_deposits_are_unrestricted()
    {
        var wallet = Wallet.Create(Guid.NewGuid());

        wallet.Deposit(1_000_000m);

        Assert.Equal(1_000_000m, wallet.Balance);
    }

    [Fact]
    public void Deposit_limit_is_enforced_after_replay()
    {
        var history = new IWalletEvent[] { new DepositLimitSet(100m), new Deposited(80m) };
        var wallet = Wallet.Load(Guid.NewGuid(), history);

        Assert.Throws<DepositLimitExceededException>(() => wallet.Deposit(30m));
    }
}
