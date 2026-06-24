using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Application.Tests;

/// <summary>
/// Behaviour every <see cref="IEventStore"/> implementation must satisfy.
/// Concrete adapters (in-memory, KurrentDB) inherit these tests so they are held
/// to one identical contract.
/// </summary>
public abstract class EventStoreContractTests
{
    protected abstract IEventStore CreateStore();

    protected static string NewStream() => $"wallet-{Guid.NewGuid():N}";

    [Fact]
    public async Task Reading_unknown_stream_returns_empty_at_version_minus_one()
    {
        var store = CreateStore();

        var slice = await store.ReadStreamAsync(NewStream());

        Assert.Empty(slice.Events);
        Assert.Equal(-1, slice.Version);
    }

    [Fact]
    public async Task Append_to_new_stream_then_read_returns_the_events()
    {
        var store = CreateStore();
        var stream = NewStream();

        var newVersion = await store.AppendAsync(
            stream, expectedVersion: -1,
            new IWalletEvent[] { new Deposited(100m), new Withdrawn(40m) });

        Assert.Equal(1, newVersion);

        var slice = await store.ReadStreamAsync(stream);
        Assert.Equal(1, slice.Version);
        Assert.Equal(2, slice.Events.Count);
        Assert.Equal(100m, Assert.IsType<Deposited>(slice.Events[0]).Amount);
        Assert.Equal(40m, Assert.IsType<Withdrawn>(slice.Events[1]).Amount);
    }

    [Fact]
    public async Task Appends_accumulate_when_expected_version_matches()
    {
        var store = CreateStore();
        var stream = NewStream();

        await store.AppendAsync(stream, -1, new IWalletEvent[] { new Deposited(100m) });
        var newVersion = await store.AppendAsync(stream, 0, new IWalletEvent[] { new Withdrawn(40m) });

        Assert.Equal(1, newVersion);

        var slice = await store.ReadStreamAsync(stream);
        Assert.Equal(1, slice.Version);
        Assert.Equal(2, slice.Events.Count);
    }

    [Fact]
    public async Task Append_with_stale_expected_version_throws_concurrency()
    {
        var store = CreateStore();
        var stream = NewStream();
        await store.AppendAsync(stream, -1, new IWalletEvent[] { new Deposited(100m) });

        // We still believe the stream is empty, but it is already at version 0.
        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            store.AppendAsync(stream, -1, new IWalletEvent[] { new Deposited(5m) }));
    }
}
