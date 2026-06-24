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
    /// Revision of the last committed event (0-based), or -1 when the wallet has
    /// no persisted events yet. Used for optimistic concurrency on append.
    /// </summary>
    public long Version { get; private set; } = -1;

    /// <summary>Lifetime sum of deposits, used to enforce the deposit limit.</summary>
    private decimal _totalDeposited;

    /// <summary>The responsible-gaming cap on cumulative deposits, if one is set.</summary>
    private decimal? _depositLimit;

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
            wallet.Version++;
        }

        return wallet;
    }

    /// <summary>
    /// Marks the uncommitted events as persisted: advances <see cref="Version"/>
    /// past them and clears the buffer. Called by the repository after a
    /// successful append to the event store.
    /// </summary>
    public void MarkChangesCommitted()
    {
        Version += _uncommittedEvents.Count;
        _uncommittedEvents.Clear();
    }

    public void SetDepositLimit(decimal limit)
    {
        RequirePositive(limit, nameof(limit));

        Raise(new DepositLimitSet(limit));
    }

    public void Deposit(decimal amount)
    {
        RequirePositive(amount, nameof(amount));
        RequireWithinDepositLimit(amount);

        Raise(new Deposited(amount));
    }

    public void Withdraw(decimal amount)
    {
        RequirePositive(amount, nameof(amount));
        RequireSufficientFunds(amount);

        Raise(new Withdrawn(amount));
    }

    public void PlaceBet(Guid betId, decimal stake)
    {
        RequirePositive(stake, nameof(stake));
        RequireSufficientFunds(stake);

        Raise(new BetPlaced(betId, stake));
    }

    public void SettleBet(Guid betId, decimal payout)
    {
        RequireNonNegative(payout, nameof(payout));

        Raise(new BetSettled(betId, payout));
    }

    private static void RequirePositive(decimal amount, string field)
    {
        if (amount <= 0m)
        {
            throw new InvalidAmountException(field, amount);
        }
    }

    private static void RequireNonNegative(decimal amount, string field)
    {
        if (amount < 0m)
        {
            throw new InvalidAmountException(field, amount);
        }
    }

    private void RequireSufficientFunds(decimal amount)
    {
        if (amount > Balance)
        {
            throw new InsufficientFundsException(Balance, amount);
        }
    }

    private void RequireWithinDepositLimit(decimal amount)
    {
        if (_depositLimit is { } limit && _totalDeposited + amount > limit)
        {
            throw new DepositLimitExceededException(limit, _totalDeposited + amount);
        }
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
                _totalDeposited += deposited.Amount;
                break;
            case DepositLimitSet depositLimitSet:
                _depositLimit = depositLimitSet.Limit;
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
