using System.Text.Json;
using System.Text.Json.Nodes;
using WagerLedger.Domain;

namespace WagerLedger.Infrastructure;

/// <summary>A wallet event in transit on the message broker, tagged with its player.</summary>
public sealed record EventEnvelope(Guid PlayerId, IWalletEvent Event);

/// <summary>
/// Serialises a published wallet event to and from a self-describing JSON message
/// (<c>{ playerId, type, data }</c>) and derives its topic routing key. The type
/// tag lets a consumer pick the concrete event record back without ambiguity.
/// </summary>
public static class EventEnvelopeSerializer
{
    public static string RoutingKey(IWalletEvent @event) =>
        $"wallet.{@event.GetType().Name.ToLowerInvariant()}";

    public static byte[] Serialize(Guid playerId, IWalletEvent @event)
    {
        var node = new JsonObject
        {
            ["playerId"] = playerId.ToString(),
            ["type"] = @event.GetType().Name,
            ["data"] = JsonSerializer.SerializeToNode(@event, @event.GetType()),
        };

        return JsonSerializer.SerializeToUtf8Bytes(node);
    }

    public static EventEnvelope Deserialize(ReadOnlySpan<byte> body)
    {
        var node = JsonNode.Parse(body.ToArray())?.AsObject()
                   ?? throw new InvalidOperationException("Empty event envelope.");

        var playerId = Guid.Parse(node["playerId"]!.GetValue<string>());
        var type = node["type"]!.GetValue<string>();
        var data = JsonSerializer.SerializeToUtf8Bytes(node["data"]);

        return new EventEnvelope(playerId, WalletEventSerializer.Deserialize(type, data));
    }
}
