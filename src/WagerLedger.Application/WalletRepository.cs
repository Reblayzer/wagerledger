using WagerLedger.Domain;

namespace WagerLedger.Application;

/// <summary>
/// Loads and persists <see cref="Wallet"/> aggregates against the event store.
/// Hides all stream access behind the <see cref="IEventStore"/> port so the rest
/// of the application never touches the store directly.
/// </summary>
public sealed class WalletRepository
{
    private readonly IEventStore _store;

    public WalletRepository(IEventStore store)
    {
        _store = store;
    }

    /// <summary>Reconstitutes a wallet by replaying its stream. An unknown player yields an empty wallet.</summary>
    public async Task<Wallet> LoadAsync(Guid playerId, CancellationToken cancellationToken = default)
    {
        var slice = await _store.ReadStreamAsync(WalletStreams.For(playerId), cancellationToken);
        return Wallet.Load(playerId, slice.Events);
    }

    /// <summary>
    /// Appends the wallet's uncommitted events using its loaded version for
    /// optimistic concurrency, then marks them committed. No-op if nothing changed.
    /// </summary>
    public async Task SaveAsync(Wallet wallet, CancellationToken cancellationToken = default)
    {
        if (wallet.UncommittedEvents.Count == 0)
        {
            return;
        }

        await _store.AppendAsync(
            WalletStreams.For(wallet.PlayerId),
            wallet.Version,
            wallet.UncommittedEvents,
            cancellationToken);

        wallet.MarkChangesCommitted();
    }
}
