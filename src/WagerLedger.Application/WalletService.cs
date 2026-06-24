using WagerLedger.Domain;

namespace WagerLedger.Application;

/// <summary>
/// Write-side orchestration for a wallet: load the aggregate, run a command,
/// persist the new events, then publish them. The publish happens only after a
/// successful save, so a rejected command leaves neither the store nor the broker
/// changed.
/// </summary>
public sealed class WalletService
{
    private readonly WalletRepository _repository;
    private readonly IEventPublisher _publisher;

    public WalletService(WalletRepository repository, IEventPublisher publisher)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public Task<decimal> DepositAsync(Guid playerId, decimal amount, CancellationToken cancellationToken = default) =>
        ExecuteAsync(playerId, wallet => wallet.Deposit(amount), cancellationToken);

    public Task<decimal> WithdrawAsync(Guid playerId, decimal amount, CancellationToken cancellationToken = default) =>
        ExecuteAsync(playerId, wallet => wallet.Withdraw(amount), cancellationToken);

    public Task<decimal> PlaceBetAsync(Guid playerId, Guid betId, decimal stake, CancellationToken cancellationToken = default) =>
        ExecuteAsync(playerId, wallet => wallet.PlaceBet(betId, stake), cancellationToken);

    public Task<decimal> SettleBetAsync(Guid playerId, Guid betId, decimal payout, CancellationToken cancellationToken = default) =>
        ExecuteAsync(playerId, wallet => wallet.SettleBet(betId, payout), cancellationToken);

    public Task<decimal> SetDepositLimitAsync(Guid playerId, decimal limit, CancellationToken cancellationToken = default) =>
        ExecuteAsync(playerId, wallet => wallet.SetDepositLimit(limit), cancellationToken);

    private async Task<decimal> ExecuteAsync(Guid playerId, Action<Wallet> command, CancellationToken cancellationToken)
    {
        var wallet = await _repository.LoadAsync(playerId, cancellationToken);

        command(wallet);

        var newEvents = wallet.UncommittedEvents.ToArray();
        await _repository.SaveAsync(wallet, cancellationToken);
        await _publisher.PublishAsync(playerId, newEvents, cancellationToken);

        return wallet.Balance;
    }
}
