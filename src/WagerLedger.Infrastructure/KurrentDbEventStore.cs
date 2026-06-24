using EventStore.Client;
using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Infrastructure;

/// <summary>
/// <see cref="IEventStore"/> backed by KurrentDB (EventStoreDB) over gRPC. Maps the
/// port's version semantics onto KurrentDB stream revisions and translates a
/// wrong-expected-version append into a <see cref="ConcurrencyException"/>.
/// </summary>
public sealed class KurrentDbEventStore : IEventStore, IDisposable
{
    private readonly EventStoreClient _client;

    public KurrentDbEventStore(string connectionString)
    {
        _client = new EventStoreClient(EventStoreClientSettings.Create(connectionString));
    }

    public async Task<StreamSlice> ReadStreamAsync(string streamName, CancellationToken cancellationToken = default)
    {
        var result = _client.ReadStreamAsync(
            Direction.Forwards, streamName, StreamPosition.Start, cancellationToken: cancellationToken);

        if (await result.ReadState == ReadState.StreamNotFound)
        {
            return new StreamSlice(Array.Empty<IWalletEvent>(), -1);
        }

        var events = new List<IWalletEvent>();
        long version = -1;
        await foreach (var resolved in result)
        {
            events.Add(WalletEventSerializer.Deserialize(resolved.Event.EventType, resolved.Event.Data.Span));
            version = resolved.Event.EventNumber.ToInt64();
        }

        return new StreamSlice(events, version);
    }

    public async Task<long> AppendAsync(
        string streamName,
        long expectedVersion,
        IReadOnlyCollection<IWalletEvent> events,
        CancellationToken cancellationToken = default)
    {
        var eventData = events.Select(WalletEventSerializer.ToEventData);

        try
        {
            var result = expectedVersion < 0
                ? await _client.AppendToStreamAsync(
                    streamName, StreamState.NoStream, eventData, cancellationToken: cancellationToken)
                : await _client.AppendToStreamAsync(
                    streamName, StreamRevision.FromInt64(expectedVersion), eventData, cancellationToken: cancellationToken);

            return result.NextExpectedStreamRevision.ToInt64();
        }
        catch (WrongExpectedVersionException)
        {
            var actual = (await ReadStreamAsync(streamName, cancellationToken)).Version;
            throw new ConcurrencyException(streamName, expectedVersion, actual);
        }
    }

    public void Dispose() => _client.Dispose();
}
