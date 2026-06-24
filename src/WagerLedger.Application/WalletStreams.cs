namespace WagerLedger.Application;

/// <summary>Maps a player to the event-store stream name for their wallet.</summary>
public static class WalletStreams
{
    public static string For(Guid playerId) => $"wallet-{playerId}";
}
