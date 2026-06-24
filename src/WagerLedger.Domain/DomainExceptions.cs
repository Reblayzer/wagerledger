namespace WagerLedger.Domain;

/// <summary>
/// Base type for violations of a wallet's domain rules. Handlers map these to
/// HTTP status codes at the API boundary; the domain never throws raw
/// <see cref="Exception"/> across a service boundary.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}

/// <summary>A withdrawal or bet would overdraw the wallet.</summary>
public sealed class InsufficientFundsException : DomainException
{
    public InsufficientFundsException(decimal balance, decimal requested)
        : base($"Insufficient funds: balance {balance}, requested {requested}.")
    {
    }
}

/// <summary>A monetary amount fell outside the range its command allows.</summary>
public sealed class InvalidAmountException : DomainException
{
    public InvalidAmountException(string field, decimal amount)
        : base($"Invalid amount for {field}: {amount}.")
    {
    }
}

/// <summary>A deposit would push cumulative deposits past the responsible-gaming limit.</summary>
public sealed class DepositLimitExceededException : DomainException
{
    public DepositLimitExceededException(decimal limit, decimal totalAfterDeposit)
        : base($"Deposit limit exceeded: limit {limit}, total would be {totalAfterDeposit}.")
    {
    }
}
