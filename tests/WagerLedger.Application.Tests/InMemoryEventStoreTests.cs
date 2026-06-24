using WagerLedger.Infrastructure;

namespace WagerLedger.Application.Tests;

public class InMemoryEventStoreTests
{
    [Fact]
    public Task Reading_unknown_stream_returns_empty_at_version_minus_one() =>
        EventStoreContract.Reading_unknown_stream_returns_empty_at_version_minus_one(new InMemoryEventStore());

    [Fact]
    public Task Append_to_new_stream_then_read_returns_the_events() =>
        EventStoreContract.Append_to_new_stream_then_read_returns_the_events(new InMemoryEventStore());

    [Fact]
    public Task Appends_accumulate_when_expected_version_matches() =>
        EventStoreContract.Appends_accumulate_when_expected_version_matches(new InMemoryEventStore());

    [Fact]
    public Task Append_with_stale_expected_version_throws_concurrency() =>
        EventStoreContract.Append_with_stale_expected_version_throws_concurrency(new InMemoryEventStore());
}
