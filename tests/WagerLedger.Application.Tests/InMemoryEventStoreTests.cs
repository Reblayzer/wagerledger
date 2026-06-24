using WagerLedger.Application;
using WagerLedger.Infrastructure;

namespace WagerLedger.Application.Tests;

public class InMemoryEventStoreTests : EventStoreContractTests
{
    protected override IEventStore CreateStore() => new InMemoryEventStore();
}
