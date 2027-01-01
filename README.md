# Awning Management Backend

[![CI](https://github.com/ZakaZbakh19/toldos-management-backend/actions/workflows/ci.yml/badge.svg)](https://github.com/ZakaZbakh19/toldos-management-backend/actions/workflows/ci.yml)

A .NET 10 API for an awning business. The central design question is what happens when SQL Server saves a product but RabbitMQ is unavailable.

**In progress.** The API exposes products, photos and authentication. Customers and [invoices](ModularBackend/ModularBackend.Domain/Entities/Invoice.cs) are domain models only.

## Follow a product from HTTP to RabbitMQ

1. **Request.** [ProductsController](ModularBackend/ModularBackend/Features/Products/ProductsController.cs) accepts `POST /api/products` under the `ProductManager` policy and sends a command through the mediator.
2. **Business logic.** The [handler](ModularBackend/ModularBackend.Application/Features/Products/CreateProduct/CreateProductCommandHandler.cs) creates a [Product](ModularBackend/ModularBackend.Domain/Entities/Product.cs), which raises a `ProductCreatedDomainEvent`.
3. **Persistence.** [UnitOfWork](ModularBackend/ModularBackend.Infrastructure/Persistence/UnitOfWork.cs) maps the event to an outbox message and saves it alongside the product in one `SaveChangesAsync` call. The API can return `201 Created` before the event reaches RabbitMQ.
4. **Delivery.** [PublisherWorker](ModularBackend/ModularBackend.Infrastructure/Messaging/PublisherWorker.cs) reads pending messages and publishes them with a bounded retry count. [ProductEventsConsumer](ModularBackend/ModularBackend.Infrastructure/Messaging/ProductEventsConsumer.cs) dispatches incoming events.

<details>
<summary>What if the worker stops just after publishing?</summary>

The broker may have received the message while the database still marks it as pending. The worker can publish it again. The [processing store](ModularBackend/ModularBackend.Infrastructure/Messaging/ProcessedIntegrationEventStore.cs) rejects duplicate inserts. One remaining issue is distinguishing a completed delivery from a failed attempt that needs another try.

</details>

## Other design decisions

| Problem | Approach | Code |
| --- | --- | --- |
| A stolen refresh token can be replayed | Rotate tokens with a conditional update, store hashes and revoke the token family on reuse | [RefreshTokenService](ModularBackend/ModularBackend.Infrastructure/Services/Identity/RefreshTokenService.cs) |
| Commands share validation and transaction logic | Run those steps in the mediator pipeline | [Behaviors](ModularBackend/ModularBackend.Application/Behaviors) |
| An empty invoice must never be issued | Enforce the rule inside the entity when calling `Issue` | [Invoice](ModularBackend/ModularBackend.Domain/Entities/Invoice.cs) |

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

## Build and test

With the .NET 10 SDK installed, run the same checks as [CI](.github/workflows/ci.yml) from the repository root.

```bash
cd ModularBackend
dotnet restore ModularBackend.slnx
dotnet build ModularBackend.slnx --no-restore -c Release
dotnet test ModularBackend.slnx --no-build -c Release
```

The xUnit tests cover [address validation](ModularBackend/ModularBackEnd.Test/Domain/ValueObjects/AddressTest.cs) and [EF Core model construction](ModularBackend/ModularBackEnd.Test/Infrastructure/ApplicationDbContextModelTests.cs). The model test uses the SQL Server provider without opening a connection. End-to-end message delivery is still on the roadmap.

<details>
<summary>Local API dependencies</summary>

Configure local credentials through user secrets or environment variables. Check the [infrastructure registrations](ModularBackend/ModularBackend.Infrastructure/DependencyInjection.cs) for the full options.

| Dependency | Configuration |
| --- | --- |
| SQL Server | `ConnectionStrings:DevConnection` |
| Redis output cache | `ConnectionStrings:Redis:PublicEndpoint` and the `Redis` section |
| RabbitMQ | `RabbitMq` section |
| Azure Blob Storage | `AzureBlobStorage` section |
| JWT authentication | `Jwt` section, including `Jwt:SecretKey` |
| Azure Key Vault | Leave `KeyVault:VaultUrl` empty to skip Key Vault |

The EF Core migrations still need to be aligned with the current model.

</details>

## Next steps

- [ ] Retry failed integration events safely (the idempotency store must allow a failed event to be processed again)
- [ ] Integration tests with Testcontainers for the outbox and the consumer
- [ ] Bring the EF Core migrations up to date with the model
- [ ] Docker Compose for the local dependencies
