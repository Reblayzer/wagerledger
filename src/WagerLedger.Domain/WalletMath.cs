namespace WagerLedger.Domain;

/// <summary>
/// The single source of truth for how each event moves a wallet's balance. Shared
/// by the write-side aggregate and the read-side projection so the two can never
/// disagree about what an event means for the balance.
/// </summary>
public static class WalletMath
{
    public static decimal BalanceDelta(IWalletEvent @event) => @event switch
    {
        Deposited deposited => deposited.Amount,
        Withdrawn withdrawn => -withdrawn.Amount,
        BetPlaced betPlaced => -betPlaced.Stake,
        BetSettled betSettled => betSettled.Payout,
        _ => 0m,
    };
}
