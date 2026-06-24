using Microsoft.EntityFrameworkCore;
using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Infrastructure;

/// <summary>
/// EF Core projection of wallet events into balance and statement tables. Balance
/// deltas come from <see cref="WalletMath"/>, so the read model can never disagree
/// with the aggregate about what an event means.
/// </summary>
public sealed class EfWalletReadModel : IWalletReadModel
{
    private readonly WalletReadModelDbContext _db;

    public EfWalletReadModel(WalletReadModelDbContext db)
    {
        _db = db;
    }

    public async Task ProjectAsync(Guid playerId, IWalletEvent @event, CancellationToken cancellationToken = default)
    {
        var balance = await _db.WalletBalances.FindAsync(new object[] { playerId }, cancellationToken);
        if (balance is null)
        {
            balance = new WalletBalanceRow { PlayerId = playerId, Balance = 0m };
            _db.WalletBalances.Add(balance);
        }

        balance.Balance += WalletMath.BalanceDelta(@event);

        if (StatementKind(@event) is { } kind)
        {
            _db.StatementEntries.Add(new StatementEntryRow
            {
                PlayerId = playerId,
                Kind = kind,
                Amount = WalletMath.BalanceDelta(@event),
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<WalletBalanceView?> GetBalanceAsync(Guid playerId, CancellationToken cancellationToken = default)
    {
        var row = await _db.WalletBalances
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.PlayerId == playerId, cancellationToken);

        return row is null ? null : new WalletBalanceView(row.PlayerId, row.Balance);
    }

    public async Task<IReadOnlyList<StatementLine>> GetStatementAsync(Guid playerId, CancellationToken cancellationToken = default)
    {
        return await _db.StatementEntries
            .AsNoTracking()
            .Where(r => r.PlayerId == playerId)
            .OrderBy(r => r.Sequence)
            .Select(r => new StatementLine(r.Sequence, r.Kind, r.Amount))
            .ToListAsync(cancellationToken);
    }

    private static string? StatementKind(IWalletEvent @event) => @event switch
    {
        Deposited => "Deposit",
        Withdrawn => "Withdrawal",
        BetPlaced => "BetPlaced",
        BetSettled => "BetSettled",
        _ => null,
    };
}
