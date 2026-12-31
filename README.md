# Awning Management Backend

[![CI](https://github.com/ZakaZbakh19/toldos-management-backend/actions/workflows/ci.yml/badge.svg)](https://github.com/ZakaZbakh19/toldos-management-backend/actions/workflows/ci.yml)

Backend for an awning (*toldos*) business, built with .NET 10. It is a personal project where I apply reliable messaging, authentication and layered architecture to a real domain.

**Status: in progress.** Products, product photos and authentication are exposed through the API. Customers and invoices exist only in the domain model.

## What is worth reading

| Problem | Approach | Code |
| --- | --- | --- |
| Saving data and publishing an event can fail separately | Transactional outbox: the event is stored in the same `SaveChanges` as the entity, and a worker publishes it later | [`UnitOfWork`](ModularBackend/ModularBackend.Infrastructure/Persistence/UnitOfWork.cs), [`PublisherWorker`](ModularBackend/ModularBackend.Infrastructure/Messaging/PublisherWorker.cs) |
| A stolen refresh token can be replayed | Rotation with an atomic conditional update, hashed tokens and revocation of the whole token family when reuse is detected | [`RefreshTokenService`](ModularBackend/ModularBackend.Infrastructure/Services/Identity/RefreshTokenService.cs) |
| Transactions and validation repeated in every handler | Pipeline behaviours on a small hand-written mediator | [`Behaviors`](ModularBackend/ModularBackend.Application/Behaviors) |

## Architecture

```mermaid
flowchart LR
    Client --> API[API<br/>controllers, auth, rate limiting]
    API --> App[Application<br/>commands, queries, behaviours]
    App --> Domain[Domain<br/>entities, value objects, events]
    Infra[Infrastructure] --> App
    Infra --> SQL[(SQL Server<br/>data + outbox)]
    Worker[Outbox worker] --> SQL
    Worker --> MQ[[RabbitMQ]]
    MQ --> Consumer[Product events consumer]
```

## Stack

.NET 10, ASP.NET Core, EF Core, SQL Server, RabbitMQ, Redis output cache, Azure Blob Storage, Azure Key Vault, xUnit, GitHub Actions.

## Build and test

```bash
cd ModularBackend
dotnet test ModularBackend.slnx
```

Running the API also needs SQL Server, RabbitMQ, Redis and Azure Blob Storage. Set the connection strings (`ConnectionStrings:DevConnection`, `Redis`, `RabbitMq`, `AzureBlobStorage`, `Jwt:SecretKey`) with user secrets, and leave `KeyVault:VaultUrl` empty to run without Azure Key Vault.

## Next steps

- [ ] Retry failed integration events safely (the idempotency store must allow a failed event to be processed again)
- [ ] Integration tests with Testcontainers for the outbox and the consumer
- [ ] Bring the EF Core migrations up to date with the model
- [ ] Docker Compose for the local dependencies
