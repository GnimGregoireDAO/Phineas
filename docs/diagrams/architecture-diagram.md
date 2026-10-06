# Component Diagram — Phineas Backend

> Related documents: [`architecture.md`](/backend/docs/architecture.md) · [`data-model.md`](./data-model.md)


This diagram shows the internal structure of the ASP.NET Core backend solution, following Clean Architecture layering, and its external dependencies.

```mermaid
graph TB
    subgraph External["External Actors"]
        React["React SPA<br/>«component»"]
        AI["AI API<br/>«component»"]
    end

    subgraph Backend["Phineas Backend Solution"]
        Api["Phineas.Api<br/>«component»"]
        App["Phineas.Application<br/>«component»"]
        Domain["Phineas.Domain<br/>«component»"]
        Infra["Phineas.Infrastructure<br/>«component»"]
        Identity["Phineas.Identity<br/>«component»"]
    end

    subgraph Data["Data Layer"]
        DB[("PostgreSQL")]
    end

    React -->|REST calls| Api
    React <-.->|SignalR Hub<br/>real-time push| Api

    Api --> App
    Api --> Identity

    App --> Domain
    App -.->|requires<br/>IVehicleRepository,<br/>IDocumentRepository| Infra
    App -.->|requires<br/>IListingGenerator| AI

    Identity --> Infra

    Infra -->|Npgsql / EF Core| DB
```

## Provided & Required Interfaces

A Component Diagram's value over a simple box-and-arrow diagram is making dependency contracts explicit — each layer only knows about *interfaces*, never about the concrete implementation behind them.

| Component | Requires (socket) | Provides (lollipop) |
|---|---|---|
| `Phineas.Api` | Services from `Phineas.Application`; authentication from `Phineas.Identity` | REST endpoints, SignalR hub (`VehicleStatusHub`) |
| `Phineas.Application` | `IVehicleRepository`, `IDocumentRepository`, `IListingRepository` (implemented by Infrastructure); `IListingGenerator` (implemented by an AI API client in Infrastructure) | Business services (`VehicleService`, `DocumentService`, etc.) |
| `Phineas.Domain` | *(nothing — no outgoing dependency)* | Entities and business rules |
| `Phineas.Infrastructure` | Npgsql / EF Core PostgreSQL provider | `IVehicleRepository`, `IDocumentRepository`, `IListingRepository`, `IListingGenerator` implementations |
| `Phineas.Identity` | `Phineas.Infrastructure` (shares the same PostgreSQL store for Identity tables) | Authentication/authorization services, JWT issuance (via Duende) |

## Why `Phineas.Domain` has no outgoing dependency

This is the most important detail in the diagram: **`Phineas.Domain` requires nothing**. No arrow leaves this component. This is the visual proof of Clean Architecture's core rule — the business rules (entities, status transitions, validation) don't know EF Core, PostgreSQL, ASP.NET Core, or any external technology exists. This is what keeps the domain logic portable and testable in isolation.
