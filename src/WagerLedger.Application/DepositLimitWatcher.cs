using WagerLedger.Domain;

namespace WagerLedger.Application;

/// <summary>A responsible-gaming alert: a player's deposits have crossed the watch threshold.</summary>
public sealed record PlayerFlagged(Guid PlayerId, decimal CumulativeDeposits, decimal Threshold);

/// <summary>
/// Responsible-gaming consumer. Tracks each player's cumulative deposits from the
/// event stream and raises a <see cref="PlayerFlagged"/> the first time a player's
/// total exceeds a configured threshold. Transport-agnostic: it consumes domain
/// events, not broker messages, so it is fully unit-testable.
/// </summary>
public sealed class DepositLimitWatcher
{
    private readonly decimal _threshold;
    private readonly Dictionary<Guid, decimal> _totalsByPlayer = new();
    private readonly HashSet<Guid> _flaggedPlayers = new();

    public DepositLimitWatcher(decimal threshold)
    {
        _threshold = threshold;
    }

    /// <summary>
    /// Processes one event. Returns a flag the first time the player's cumulative
    /// deposits exceed the threshold, otherwise null.
    /// </summary>
    public PlayerFlagged? Handle(Guid playerId, IWalletEvent @event)
    {
        if (@event is not Deposited deposited)
        {
            return null;
        }

        var total = _totalsByPlayer.GetValueOrDefault(playerId) + deposited.Amount;
        _totalsByPlayer[playerId] = total;

        if (total > _threshold && _flaggedPlayers.Add(playerId))
        {
            return new PlayerFlagged(playerId, total, _threshold);
        }

        return null;
    }
}
