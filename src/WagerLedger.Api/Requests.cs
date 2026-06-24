namespace WagerLedger.Api;

public sealed record AmountRequest(decimal Amount);

public sealed record LimitRequest(decimal Limit);

public sealed record StakeRequest(decimal Stake);

public sealed record PayoutRequest(decimal Payout);
