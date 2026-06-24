using System.Text.Json;
using EventStore.Client;
using WagerLedger.Domain;

namespace WagerLedger.Infrastructure;

/// <summary>
/// Translates wallet domain events to and from KurrentDB <see cref="EventData"/>.
/// The event's type name is stored as the stream event type and used to pick the
/// concrete record back on read.
/// </summary>
internal static class WalletEventSerializer
{
    private static readonly IReadOnlyDictionary<string, Type> TypeByName = new Dictionary<string, Type>
    {
        [nameof(Deposited)] = typeof(Deposited),
        [nameof(Withdrawn)] = typeof(Withdrawn),
        [nameof(BetPlaced)] = typeof(BetPlaced),
        [nameof(BetSettled)] = typeof(BetSettled),
        [nameof(DepositLimitSet)] = typeof(DepositLimitSet),
    };

    public static EventData ToEventData(IWalletEvent @event)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(@event, @event.GetType());
        return new EventData(Uuid.NewUuid(), @event.GetType().Name, json);
    }

    public static IWalletEvent Deserialize(string eventType, ReadOnlySpan<byte> data)
    {
        if (!TypeByName.TryGetValue(eventType, out var type))
        {
            throw new InvalidOperationException($"Unknown wallet event type '{eventType}'.");
        }

        return (IWalletEvent)JsonSerializer.Deserialize(data, type)!;
    }
}
