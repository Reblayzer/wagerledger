using WagerLedger.Domain;

namespace WagerLedger.Application;

/// <summary>A read of a wallet's event stream: its events and current revision.</summary>
/// <param name="Events">Events in stream order.</param>
/// <param name="Version">
/// Revision of the last event (0-based), or -1 when the stream is empty or absent.
/// </param>
public sealed record StreamSlice(IReadOnlyList<IWalletEvent> Events, long Version);

/// <summary>
/// Append-only store for wallet event streams. Implementations provide optimistic
/// concurrency: an append succeeds only if the stream is at the expected version.
/// This is the port; adapters (in-memory, KurrentDB) live in Infrastructure.
/// </summary>
public interface IEventStore
{
    /// <summary>Reads the full stream. An unknown stream reads as empty at version -1.</summary>
    Task<StreamSlice> ReadStreamAsync(string streamName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Appends events to a stream. <paramref name="expectedVersion"/> is the revision
    /// the caller last observed (-1 to require the stream not yet exist). Throws
    /// <see cref="ConcurrencyException"/> if the stream has moved on. Returns the new
    /// revision of the last appended event.
    /// </summary>
    Task<long> AppendAsync(
        string streamName,
        long expectedVersion,
        IReadOnlyCollection<IWalletEvent> events,
        CancellationToken cancellationToken = default);
}
