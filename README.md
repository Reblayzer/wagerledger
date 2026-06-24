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

## Persistence: the event store

The write side persists through the `IEventStore` port (append with an expected
version, read a stream). `WalletRepository` loads a wallet by replaying its
stream and saves its uncommitted events with **optimistic concurrency** — a
concurrent write that moved the stream on raises `ConcurrencyException`.

Two adapters satisfy one shared contract (`EventStoreContract`):

- **`InMemoryEventStore`** — in-process, for unit tests and local dev.
- **`KurrentDbEventStore`** — real KurrentDB (EventStoreDB) over gRPC, events
  stored as JSON. Held to the identical contract via integration tests.

## Messaging and the responsible-gaming consumer

After a wallet's events are persisted, `WalletService` publishes them through the
`IEventPublisher` port — only after a successful save, so a rejected command
changes neither the store nor the broker. The RabbitMQ adapter sends one
self-describing JSON envelope per event to a durable topic exchange, routed by
type (`wallet.deposited`, `wallet.betsettled`, …).

The **deposit-limit watcher** is an independent consumer: it subscribes to
deposit events, tracks each player's cumulative deposits, and raises a
`PlayerFlagged` alert the first time a player crosses a configured threshold —
the responsible-gaming rule, decoupled from the write side. Its core logic
consumes domain events (not broker messages), so it is unit-tested in isolation
and exercised end to end against RabbitMQ.

## Read side: projection and API

A projector subscribes to wallet events and builds a read model in Microsoft SQL
Server (EF Core): a current balance per player and a signed statement of every
money-moving event. The ASP.NET Core API reads only from that read model and
issues commands through `WalletService`.

All responses use one envelope — `{ ok: true, data }` or
`{ ok: false, error: { code, message } }`. Domain rule violations map to `400`
(with codes like `insufficient_funds`, `deposit_limit_exceeded`), a concurrency
conflict to `409`, an unknown wallet to `404`.

| Method & path | Purpose |
|---------------|---------|
| `POST /wallets/{playerId}/deposit` | `{ amount }` → new balance |
| `POST /wallets/{playerId}/withdraw` | `{ amount }` → new balance |
| `POST /wallets/{playerId}/bets` | `{ stake }` → `{ betId, balance }` |
| `POST /wallets/{playerId}/bets/{betId}/settle` | `{ payout }` → new balance |
| `POST /wallets/{playerId}/deposit-limit` | `{ limit }` → new balance |
| `GET /wallets/{playerId}/balance` | current balance |
| `GET /wallets/{playerId}/statement` | ordered statement lines |

## Build and test

Requires the .NET 8 SDK. Unit tests need no infrastructure:

```bash
dotnet build
dotnet test
```

The KurrentDB integration tests run against a container and **skip gracefully**
when it is not up. To run them for real:

```bash
docker compose up -d        # starts KurrentDB on localhost:2113
dotnet test
```

## Roadmap

- [x] Event-sourced `Wallet` aggregate with replay
- [x] Domain invariants: overdraft, amount validation, deposit limit
- [x] `IEventStore` port + `WalletRepository` with optimistic concurrency
- [x] KurrentDB event store adapter + integration tests (`docker compose`)
- [x] RabbitMQ publish + deposit-limit consumer
- [x] Microsoft SQL Server projection + read model (EF Core)
- [x] ASP.NET Core API: commands + balance/statement queries
- [x] Dockerfile + `azure-pipelines.yml` (build, test, image)

## Repository layout

```
src/
  WagerLedger.Domain/          # pure domain: Wallet aggregate, events, exceptions
  WagerLedger.Application/     # ports, WalletService, WalletRepository, read model, deposit-limit watcher
  WagerLedger.Infrastructure/  # KurrentDB + RabbitMQ + EF Core SQL Server adapters (and in-memory)
  WagerLedger.Api/             # ASP.NET Core minimal API + background projector
tests/
  WagerLedger.Domain.Tests/        # domain (replay, invariants, deposit limit)
  WagerLedger.Application.Tests/   # event-store contract, repository, service, read model, watcher
  WagerLedger.Integration.Tests/   # KurrentDB, RabbitMQ, SQL Server against docker compose
  WagerLedger.Api.Tests/           # API end-to-end via WebApplicationFactory
docker-compose.yml               # local KurrentDB + RabbitMQ + SQL Server
Dockerfile                       # multi-stage build for the API
azure-pipelines.yml              # CI: build, test, container image
```
