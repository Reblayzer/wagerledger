using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Application.Tests;

public class DepositLimitWatcherTests
{
    [Fact]
    public void Deposits_below_the_threshold_do_not_flag()
    {
        var watcher = new DepositLimitWatcher(threshold: 100m);

        var flag = watcher.Handle(Guid.NewGuid(), new Deposited(60m));

        Assert.Null(flag);
    }

    [Fact]
    public void A_deposit_that_takes_the_total_over_the_threshold_flags_the_player()
    {
        var watcher = new DepositLimitWatcher(threshold: 100m);
        var playerId = Guid.NewGuid();

        Assert.Null(watcher.Handle(playerId, new Deposited(60m)));
        var flag = watcher.Handle(playerId, new Deposited(60m));

        Assert.NotNull(flag);
        Assert.Equal(playerId, flag!.PlayerId);
        Assert.Equal(120m, flag.CumulativeDeposits);
        Assert.Equal(100m, flag.Threshold);
    }

    [Fact]
    public void A_total_exactly_at_the_threshold_does_not_flag()
    {
        var watcher = new DepositLimitWatcher(threshold: 100m);
        var playerId = Guid.NewGuid();

        watcher.Handle(playerId, new Deposited(60m));
        var flag = watcher.Handle(playerId, new Deposited(40m));

        Assert.Null(flag);
    }

    [Fact]
    public void A_player_is_flagged_only_once()
    {
        var watcher = new DepositLimitWatcher(threshold: 100m);
        var playerId = Guid.NewGuid();
        watcher.Handle(playerId, new Deposited(120m));

        var second = watcher.Handle(playerId, new Deposited(10m));

        Assert.Null(second);
    }

    [Fact]
    public void Non_deposit_events_are_ignored()
    {
        var watcher = new DepositLimitWatcher(threshold: 100m);
        var playerId = Guid.NewGuid();

        Assert.Null(watcher.Handle(playerId, new Withdrawn(10m)));
        Assert.Null(watcher.Handle(playerId, new BetPlaced(Guid.NewGuid(), 10m)));
        // Deposits still accumulate normally afterwards.
        Assert.NotNull(watcher.Handle(playerId, new Deposited(150m)));
    }

    [Fact]
    public void Totals_are_tracked_per_player()
    {
        var watcher = new DepositLimitWatcher(threshold: 100m);
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();

        watcher.Handle(alice, new Deposited(80m));
        var bobFlag = watcher.Handle(bob, new Deposited(80m));

        Assert.Null(bobFlag);
    }
}
