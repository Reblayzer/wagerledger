namespace WagerLedger.Domain;

/// <summary>
/// Marker for every domain event that can appear in a wallet's event stream.
/// Events are immutable facts; they are the source of truth from which the
/// wallet's balance is derived by replay.
/// </summary>
public interface IWalletEvent
{
}

/// <summary>Money was added to the wallet.</summary>
public sealed record Deposited(decimal Amount) : IWalletEvent;

/// <summary>Money was taken out of the wallet.</summary>
public sealed record Withdrawn(decimal Amount) : IWalletEvent;

/// <summary>A bet was placed; its stake is held out of the available balance.</summary>
public sealed record BetPlaced(Guid BetId, decimal Stake) : IWalletEvent;

/// <summary>A bet was settled; the payout (zero if lost) is credited back.</summary>
public sealed record BetSettled(Guid BetId, decimal Payout) : IWalletEvent;

/// <summary>A responsible-gaming cap on cumulative deposits was set.</summary>
public sealed record DepositLimitSet(decimal Limit) : IWalletEvent;
