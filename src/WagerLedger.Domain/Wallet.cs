namespace WagerLedger.Domain;

/// <summary>
/// Event-sourced player wallet. State (the balance) is derived by replaying
/// the wallet's event stream; commands append new events rather than mutating
/// the balance in place.
/// </summary>
public sealed class Wallet
{
    private readonly List<IWalletEvent> _uncommittedEvents = new();

    private Wallet(Guid playerId)
    {
        PlayerId = playerId;
    }

    public Guid PlayerId { get; }

    public decimal Balance { get; private set; }

    /// <summary>
    /// Events raised since the wallet was loaded, awaiting persistence to the
    /// event store. Cleared once committed.
    /// </summary>
    public IReadOnlyList<IWalletEvent> UncommittedEvents => _uncommittedEvents;

    public static Wallet Create(Guid playerId) => new(playerId);

    /// <summary>
    /// Reconstitutes a wallet by replaying its persisted event stream. Replayed
    /// events are applied to state but are not treated as uncommitted, since they
    /// already live in the event store.
    /// </summary>
    public static Wallet Load(Guid playerId, IEnumerable<IWalletEvent> history)
    {
        var wallet = new Wallet(playerId);
        foreach (var @event in history)
        {
            wallet.Apply(@event);
        }

        return wallet;
    }

    public void Deposit(decimal amount)
    {
        Raise(new Deposited(amount));
    }

    public void Withdraw(decimal amount)
    {
        Raise(new Withdrawn(amount));
    }

    public void PlaceBet(Guid betId, decimal stake)
    {
        Raise(new BetPlaced(betId, stake));
    }

    public void SettleBet(Guid betId, decimal payout)
    {
        Raise(new BetSettled(betId, payout));
    }

    /// <summary>Records a new event and applies it to the in-memory state.</summary>
    private void Raise(IWalletEvent @event)
    {
        Apply(@event);
        _uncommittedEvents.Add(@event);
    }

    /// <summary>Mutates state from an event. The only place balance changes.</summary>
    private void Apply(IWalletEvent @event)
    {
        switch (@event)
        {
            case Deposited deposited:
                Balance += deposited.Amount;
                break;
            case Withdrawn withdrawn:
                Balance -= withdrawn.Amount;
                break;
            case BetPlaced betPlaced:
                Balance -= betPlaced.Stake;
                break;
            case BetSettled betSettled:
                Balance += betSettled.Payout;
                break;
        }
    }
}
