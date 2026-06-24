using System.Collections.Concurrent;
using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Infrastructure;

/// <summary>
/// Thread-safe in-process <see cref="IEventStore"/>. Useful for unit tests and
/// local development; it is the same contract the KurrentDB adapter satisfies, so
/// code written against the port behaves identically against either.
/// </summary>
public sealed class InMemoryEventStore : IEventStore
{
    private readonly ConcurrentDictionary<string, List<IWalletEvent>> _streams = new();

    public Task<StreamSlice> ReadStreamAsync(string streamName, CancellationToken cancellationToken = default)
    {
        if (!_streams.TryGetValue(streamName, out var events))
        {
            return Task.FromResult(new StreamSlice(Array.Empty<IWalletEvent>(), -1));
        }

        lock (events)
        {
            var snapshot = events.ToArray();
            return Task.FromResult(new StreamSlice(snapshot, snapshot.Length - 1));
        }
    }

    public Task<long> AppendAsync(
        string streamName,
        long expectedVersion,
        IReadOnlyCollection<IWalletEvent> events,
        CancellationToken cancellationToken = default)
    {
        var stream = _streams.GetOrAdd(streamName, _ => new List<IWalletEvent>());

        lock (stream)
        {
            var currentVersion = stream.Count - 1;
            if (currentVersion != expectedVersion)
            {
                throw new ConcurrencyException(streamName, expectedVersion, currentVersion);
            }

            stream.AddRange(events);
            return Task.FromResult((long)(stream.Count - 1));
        }
    }
}
