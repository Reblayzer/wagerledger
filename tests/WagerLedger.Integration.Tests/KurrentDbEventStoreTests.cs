using WagerLedger.Application.Tests;
using WagerLedger.Infrastructure;

namespace WagerLedger.Integration.Tests;

/// <summary>
/// Runs the shared <see cref="EventStoreContract"/> scenarios against a real
/// KurrentDB instance (see docker-compose.yml). Each test skips gracefully when
/// the database is not reachable, so the suite stays green without infrastructure.
/// </summary>
public class KurrentDbEventStoreTests : IAsyncLifetime
{
    private const string ConnectionString = "esdb://localhost:2113?tls=false";

    private bool _available;

    public async Task InitializeAsync()
    {
        try
        {
            using var probe = new KurrentDbEventStore(ConnectionString);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await probe.ReadStreamAsync($"probe-{Guid.NewGuid():N}", timeout.Token);
            _available = true;
        }
        catch
        {
            _available = false;
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private KurrentDbEventStore RequireStore()
    {
        Skip.IfNot(_available, "KurrentDB not reachable; start it with `docker compose up -d`.");
        return new KurrentDbEventStore(ConnectionString);
    }

    [SkippableFact]
    public Task Reading_unknown_stream_returns_empty_at_version_minus_one() =>
        EventStoreContract.Reading_unknown_stream_returns_empty_at_version_minus_one(RequireStore());

    [SkippableFact]
    public Task Append_to_new_stream_then_read_returns_the_events() =>
        EventStoreContract.Append_to_new_stream_then_read_returns_the_events(RequireStore());

    [SkippableFact]
    public Task Appends_accumulate_when_expected_version_matches() =>
        EventStoreContract.Appends_accumulate_when_expected_version_matches(RequireStore());

    [SkippableFact]
    public Task Append_with_stale_expected_version_throws_concurrency() =>
        EventStoreContract.Append_with_stale_expected_version_throws_concurrency(RequireStore());
}
