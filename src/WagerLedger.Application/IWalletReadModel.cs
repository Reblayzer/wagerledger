using WagerLedger.Domain;

namespace WagerLedger.Application;

/// <summary>A player's current balance, served from the read model.</summary>
public sealed record WalletBalanceView(Guid PlayerId, decimal Balance);

/// <summary>One line of a wallet statement; <see cref="Amount"/> is the signed effect on the balance.</summary>
public sealed record StatementLine(long Sequence, string Kind, decimal Amount);

/// <summary>
/// The read side: a projection of wallet events into queryable balance and
/// statement views. The projector feeds it; the API reads from it.
/// </summary>
public interface IWalletReadModel
{
    Task ProjectAsync(Guid playerId, IWalletEvent @event, CancellationToken cancellationToken = default);

    Task<WalletBalanceView?> GetBalanceAsync(Guid playerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatementLine>> GetStatementAsync(Guid playerId, CancellationToken cancellationToken = default);
}
