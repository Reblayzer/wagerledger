namespace WagerLedger.Application;

/// <summary>
/// Thrown when an append is attempted against a stream whose current version no
/// longer matches the version the caller expected — i.e. a concurrent writer got
/// there first. Callers should reload the aggregate and retry.
/// </summary>
public sealed class ConcurrencyException : Exception
{
    public ConcurrencyException(string streamName, long expectedVersion, long actualVersion)
        : base($"Concurrency conflict on stream '{streamName}': expected version " +
               $"{expectedVersion}, but stream is at {actualVersion}.")
    {
        StreamName = streamName;
        ExpectedVersion = expectedVersion;
        ActualVersion = actualVersion;
    }

    public string StreamName { get; }

    public long ExpectedVersion { get; }

    public long ActualVersion { get; }
}
