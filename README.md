# WagerLedger

An **event-sourced player wallet and betting ledger** in .NET. Every balance
change is an append-only domain event: the events are the source of truth, the
balance is a projection, and the full history is auditable by replay — the
natural shape for a financial ledger.

> Portfolio project. No real money, no production deployment, no "used by X"
> claims. Everything here is built to be explained end to end.

## Why event sourcing

A wallet's balance is never stored and mutated in place. Instead each command
(`Deposit`, `Withdraw`, `PlaceBet`, `SettleBet`) appends an immutable event to
the wallet's stream. The current balance is derived by replaying those events.
This gives a complete, tamper-evident audit trail for free and makes
responsible-gaming rules (like a deposit limit) provable from history.

## Architecture

```
            Command (HTTP)                 Domain events                 Read model
Client ───► ASP.NET Core API ──► Wallet aggregate ──► KurrentDB stream ──► Projector ──► MS SQL Server
                                       │                  (wallet-{id})         │              ▲
                                       │                                        │              │
                                       └──────────► RabbitMQ topic exchange ◄───┘        API queries
                                                          │
                                            ┌─────────────┼─────────────┐
                                       Limit/compliance   Statement   (future: payment
                                          consumer        consumer       fulfilment)
```

- **Write side:** commands load the wallet aggregate by replaying its KurrentDB
  stream, validate invariants (no overdraft, deposit limit not exceeded), and
  append new events with optimistic concurrency.
- **Read side:** a projector subscribes to the event store and updates
  balance/statement tables in Microsoft SQL Server; the API reads only from SQL
  Server.
- **Messaging:** the same events are published to RabbitMQ so independent
  consumers (deposit-limit/compliance watcher, statement builder) react without
  coupling to the write side.

## The domain model (built)

The pure domain lives in `src/WagerLedger.Domain` with **no infrastructure
dependencies**, fully covered by xUnit tests.

| Command | Event | Rule |
|---------|-------|------|
| `Deposit` | `Deposited` | amount > 0; cumulative deposits must stay within the deposit limit |
| `Withdraw` | `Withdrawn` | amount > 0; cannot overdraw the balance |
| `PlaceBet` | `BetPlaced` | stake > 0; stake cannot exceed the balance |
| `SettleBet` | `BetSettled` | payout ≥ 0 (zero for a losing bet) |
| `SetDepositLimit` | `DepositLimitSet` | responsible-gaming cap on cumulative deposits |

`Wallet.Load(playerId, history)` reconstitutes a wallet by replaying its event
stream. Invariants — including the deposit limit and its running total — are
rebuilt from events, so they hold for reconstituted wallets too. Violations
throw typed `DomainException`s (`InsufficientFundsException`,
`InvalidAmountException`, `DepositLimitExceededException`) that the API layer
maps to HTTP status codes.

## Tech stack

C# / .NET 8 · Event Sourcing · KurrentDB (EventStore) · RabbitMQ · Microsoft SQL
Server · Docker · Azure Pipelines · xUnit.

## Build and test

Requires the .NET 8 SDK.

```bash
dotnet build
dotnet test
```

## Roadmap

- [x] Event-sourced `Wallet` aggregate with replay
- [x] Domain invariants: overdraft, amount validation, deposit limit
- [ ] KurrentDB event store: append + load by replay with optimistic concurrency
- [ ] RabbitMQ publish + deposit-limit consumer
- [ ] Microsoft SQL Server projection + read API (ASP.NET Core)
- [ ] `docker compose` for KurrentDB + RabbitMQ + SQL Server + API + worker
- [ ] Integration tests against the containerised infrastructure
- [ ] `azure-pipelines.yml` (build + test)

## Repository layout

```
src/
  WagerLedger.Domain/          # pure domain: Wallet aggregate, events, exceptions
tests/
  WagerLedger.Domain.Tests/    # xUnit domain tests (replay, invariants, deposit limit)
```
