# Hash Processing

Two .NET 10 applications that generate and process SHA1 hashes through RabbitMQ, backed by MariaDB.

```
┌─────────────────┐  40,000 msgs   ┌──────────┐   4 parallel    ┌───────────────────┐        ┌─────────┐
│ HashProcessing  │ ─────────────▶ │ RabbitMQ │ ──────────────▶ │ HashProcessing    │ ─────▶ │ MariaDB │
│ .Api            │ parallel       │ 'hashes' │   consumers     │ .Processor        │ batch  │         │
│ POST /hashes    │ batches        │ queue    │                 │ (BackgroundService)│ insert │         │
│ GET  /hashes ◀──┼────────────────┼──────────┼─────────────────┼───── reads pre-aggregated ──┤         │
└─────────────────┘                └──────────┘                 └───────────────────┘        └─────────┘
```

## Projects

| Project | Description |
|---|---|
| `HashProcessing.Api` | REST API: generates hashes and publishes them; returns daily counts |
| `HashProcessing.Processor` | Background worker: consumes the queue with 4 parallel consumers and persists to MariaDB |
| `HashProcessing.Infrastructure` | Shared layer: EF Core (Pomelo/MariaDB) DbContext, migrations, repositories, RabbitMQ connection handling |
| `HashProcessing.Tests` | Unit tests (xUnit) |

## Endpoints

- `POST /hashes` — generates 40,000 random SHA1 hashes and publishes each one as an individual message to the `hashes` queue. Returns `202 Accepted`.
- `GET /hashes` — returns the number of processed hashes grouped by day:

```json
{
  "hashes": [
    { "date": "2026-08-04", "count": 40000 },
    { "date": "2026-08-05", "count": 80000 }
  ]
}
```

## Optional features implemented

- **Parallel batch publishing** — the API splits the 40,000 hashes into batches (`HashGeneration:PublishBatchSize`, default 5,000) and publishes them concurrently (`MaxPublishParallelism`, default 4), each batch on its own channel with publisher confirmations. Every hash is still an individual message.
- **No on-the-fly aggregation** — the processor maintains a `daily_hash_counts` table transactionally with every batch insert (`INSERT … ON DUPLICATE KEY UPDATE`). `GET /hashes` reads that table directly instead of running `GROUP BY` over the `hashes` table.

## Design notes

- **Batched, acked consumption** — each of the 4 consumers owns a dedicated AMQP channel, buffers messages via `System.Threading.Channels`, persists them in batches (size/interval configurable) in a single transaction, and only then sends a cumulative ack. A failed batch is nacked and redelivered → at-least-once delivery.
- **One connection, many channels** — a shared lazily-created RabbitMQ connection (`IRabbitMqConnectionProvider`); channels are created per unit of work since they are cheap but not thread-safe.
- **Patterns** — repository pattern for data access, options pattern with data-annotation validation (`ValidateOnStart`), constructor DI throughout, `IDbContextFactory` for context lifetime control in background/parallel work, central package management (`Directory.Packages.props`).
- **Schema** — `hashes (id BIGINT PK AI, date DATE indexed, sha1 CHAR(40))`, `daily_hash_counts (date DATE PK, count BIGINT)`. Applied automatically at startup via EF Core migrations (both apps call `MigrateAsync`; the first one up creates the schema).

## Prerequisites

- .NET 10 SDK
- MariaDB (10.6+)
- RabbitMQ

## Setup

1. Install and start the servers (macOS example):

```bash
brew install mariadb rabbitmq
brew services start mariadb
brew services start rabbitmq
```

2. Create the database and application user (recent MariaDB versions
   authenticate `root` via unix_socket, so the apps use a dedicated user):

```bash
sudo mariadb -u root -e "CREATE DATABASE IF NOT EXISTS hashes_db; \
  CREATE USER IF NOT EXISTS 'hashes'@'localhost' IDENTIFIED BY 'hashes'; \
  GRANT ALL PRIVILEGES ON hashes_db.* TO 'hashes'@'localhost'; FLUSH PRIVILEGES;"
```

Tables and the RabbitMQ queue need no manual setup: EF Core migrations run at
startup and create the schema, and both apps declare the `hashes` queue
automatically. If your credentials differ, adjust `ConnectionStrings:HashesDb`
and the `RabbitMq` section in `src/HashProcessing.Api/appsettings.json` and
`src/HashProcessing.Processor/appsettings.json`.

3. Run both applications (any order — migrations are applied by whichever starts first):

```bash
dotnet run --project src/HashProcessing.Processor
dotnet run --project src/HashProcessing.Api
```

4. Try it:

```bash
curl -X POST http://localhost:5080/hashes
curl http://localhost:5080/hashes
```

Swagger UI: `http://localhost:5080/swagger` (OpenAPI document at `http://localhost:5080/openapi/v1.json`).
RabbitMQ management UI (if enabled): `http://localhost:15672` (guest/guest).

## Tests

```bash
dotnet test
```

## Regenerating migrations

Migrations live in `src/HashProcessing.Infrastructure/Data/Migrations`. To add one:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> --project src/HashProcessing.Infrastructure --startup-project src/HashProcessing.Api
```
