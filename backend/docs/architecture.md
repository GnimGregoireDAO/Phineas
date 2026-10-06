# Backend Architecture — Phineas

> Related documents: [`overview.md`](/docs/analysis/overview.md) · [`requirements.md`](/docs/analysis/requirements.md) · [`data-model.md`](../database/data-model.md)

---

## 1. Architecture Style

Phineas is built as a **decoupled architecture** with two independent codebases:
- A **backend**: an ASP.NET Core Web API solution, exposing all business operations as REST endpoints
- A **frontend**: a standalone React single-page application, consuming the API over HTTPS

The two do not share code and communicate exclusively through HTTP (REST + SignalR). There is no server-rendered UI (Razor).

## 2. Repository Structure

Both codebases live in the same Git repository (monorepo), under clearly separated top-level folders, so the team can run and deploy each independently while still sharing one issue tracker and CI pipeline.

```
/phineas
  /backend                    → ASP.NET Core solution (see Section 5)
  /frontend                   → React application (see Section 5)
  /docs                        → Project documentation (this folder)
  .gitlab-ci.yml
```

## 3. High-Level Diagram

```mermaid
graph LR
    React["React SPA<br/>(frontend)"] -->|REST / JSON over HTTPS| API["ASP.NET Core Web API<br/>(backend)"]
    API --> Identity["ASP.NET Core Identity"]
    Identity --> Duende["Duende IdentityServer<br/>(JWT issuance)"]
    React -->|Bearer JWT| API
    API --> EF["Entity Framework Core"]
    EF --> DB[("Postgre SQL")]
    API --> SignalR["SignalR Hub<br/>(VehicleStatusHub)"]
    SignalR -.->|real-time push| React
    API -->|HTTPS| AI[["External AI API"]]
```

> Source file for the detailed version: `docs/diagrams/architecture-diagram.md`.

## 4. Layers

### Backend (`/backend`)

| Layer | Technology | Responsibility |
|---|---|---|
| API | ASP.NET Core Web API | Exposes business operations as REST endpoints; documented via Swagger/OpenAPI; validates JWTs on protected routes |
| Application | C# services layer | Business use cases, orchestration, validation — see "Domain vs Application" below |
| Domain | Plain C# | Entities and business rules, no external dependencies |
| Infrastructure | Entity Framework Core | ORM, migrations, LINQ queries, SignalR hub implementation |
| Identity | ASP.NET Core Identity → Duende IdentityServer | User accounts, roles, authentication, JWT issuance |
| Persistence |  Postgre SQL | Relational storage |

### Frontend (`/frontend`)

| Layer | Technology | Responsibility |
|---|---|---|
| UI | React (Vite + TypeScript) | All screens: inventory, QR scanning, dashboards, document management, listings |
| Auth | OIDC client (e.g. `oidc-client-ts`) | Redirects to Duende for login, stores and refreshes the JWT |
| State / Data | React Query | API calls, caching, real-time state sync |
| Real-time | SignalR JS client | Subscribes to `VehicleStatusHub` for live dashboard updates |
| i18n | `react-i18next` | FR/EN/ES translations |

### Domain vs Application — why two separate layers

- **`Domain`** is the pure business core: entities (`Vehicle`, `Document`, `StatusHistory`, etc.), enums, and rules that belong intrinsically to an object (e.g. "a vehicle cannot go from `Sold` back to `InInspection`"). This layer has **no dependency** on EF Core, ASP.NET Core, or the database — it's plain C#.
- **`Application`** orchestrates use cases: services that use Domain entities to carry out a full action (e.g. `VehicleService.UpdateStatusAsync()` — fetch the vehicle, check the rule, save, trigger a SignalR notification). It also holds the DTOs (the shapes actually sent/received through the API, distinct from the entities) and request validation.

In short: **Domain** defines *what a vehicle is and its rules*; **Application** defines *what happens when someone scans a QR code*.

## 5. Project Structure

```
/backend
  /Phineas.Api                → Web API project (controllers, Program.cs, Swagger, JWT auth middleware)
  /Phineas.Application         → Services, DTOs, validation (FluentValidation)
  /Phineas.Domain               → Entities, enums, domain rules (no external dependencies)
  /Phineas.Infrastructure       → EF Core DbContext, migrations, repository implementations, SignalR hub
  /Phineas.Identity             → ASP.NET Core Identity configuration, Duende IdentityServer host/config
  /Phineas.Tests                → Unit and integration tests

/frontend
  /src
    /features                   → Feature-based folders (inventory, qr-scan, dashboard, documents, listings)
    /shared                     → Shared components, hooks, API client
    /i18n                       → Localization resources (FR/EN/ES)
    main.tsx
  vite.config.ts
```

Where entities concretely live, to make the Domain/Application split tangible:

```
/Phineas.Domain
  /Entities
    Vehicle.cs           ← the class itself (properties, no DB logic)
    Document.cs
    StatusHistory.cs
  /Enums
    VehicleStatus.cs
/Phineas.Application
  /Services
    VehicleService.cs    ← uses Vehicle.cs to perform actions
  /DTOs
    VehicleDto.cs          ← what actually travels through the API
/Phineas.Infrastructure
  /Persistence
    AppDbContext.cs        ← EF Core maps Vehicle.cs to a SQL table here
    /Migrations
```

EF Core (in `Infrastructure`) is the **only** layer that knows `Vehicle` maps to a SQL table — `Domain` has no awareness of this, which keeps business rules testable and portable.

Clean Architecture dependency direction: `Api` → `Application` → `Domain`; `Infrastructure` implements interfaces defined in `Application` (dependency inversion).


## 6. API Design

- REST conventions, resource-based routes:
  - `GET/POST /api/v1/vehicles`
  - `GET/PUT/DELETE /api/v1/vehicles/{id}`
  - `POST /api/v1/vehicles/{id}/status` — update status via QR scan
  - `GET/POST /api/v1/documents`
  - `POST /api/v1/listings/generate` — AI listing generation
  - `POST /api/v1/transactions/{id}/approve` / `/reject`
- **Versioning:** URL-based (`/api/v1/...`)
- Documented via **Swagger/OpenAPI**, available at `/swagger` in development only
- Standard HTTP status codes (200/201/204 success, 400 validation, 401/403 auth, 404 not found, 409 conflict)

## 7. Real-Time Communication (SignalR)

- Hub: **`VehicleStatusHub`**, mapped at `/hubs/vehicle-status`
- Flow: user updates a vehicle's status (via QR scan or inventory screen) → API persists the change via EF Core → API calls `hubContext.Clients.All.SendAsync("VehicleStatusChanged", payload)` → React dashboard, subscribed via the SignalR JS client, updates instantly
- Clients reconnect automatically on connection loss; the React app shows a "reconnecting" indicator in the meantime
- No polling — genuine push-based communication, as required by the course

## 8. Data Access

- Entity Framework Core, Code-First with migrations
- See [`data-model.md`](/data-model.md) for entities, relationships, and cardinalities
- Migrations tracked in source control (`/backend/Phineas.Infrastructure/Migrations`); applied via `dotnet ef database update`
- Repository pattern used in `Infrastructure`, with interfaces defined in `Application`, to keep business logic testable without a live database

## 10. External Integrations

| Integration | Purpose | Notes |
|---|---|---|
| AI API | Generates vehicle listing descriptions | Provider will be confirmed by the team — called server-side from `Phineas.Api`, never directly from the React client, to keep API keys off the frontend |

## 11. Security Considerations

- All traffic over HTTPS/TLS, enforced via `UseHttpsRedirection()` and HSTS in production
- CORS restricted to the frontend's origin(s) (e.g. `https://phineas.app` in production, `http://localhost:5173` in development)
- Financial documents: access restricted by role + every access logged in an audit trail table (see `requirements.md` RG-04)
- Secrets (SQL connection string, AI API key, Duende signing keys) stored via **.NET User Secrets** in development and **environment variables** in production/CI — never committed to the repo
- Data minimization applied at the data model level; personal data limited to what's strictly needed per `requirements.md` section 6

## 12. Localization (FR/EN/ES)

- Backend: ASP.NET Core's built-in localization (`.resx` resource files) for server-generated messages (validation errors, API error messages)
- Frontend: `react-i18next` for UI labels, menus, and content, with translation files under `/frontend/src/i18n`
- Language preference: stored on the user's Identity profile (custom `PreferredLanguage` field) so it persists across sessions — **to confirm with the client (see Q4 in `requirements.md`)**

## 13. Deployment

- **Backend:** Oracle Cloud or Docker container 
- **Frontend:** Cloudflare, or any static host, since it's a fully decoupled SPA
- **Environments:** `Development` (local), `Staging` (optional, for client demos), `Production` (final delivery)
- **Database:** Supabase for Postgre SQL
- **CI/CD:** GitLab CI pipeline — separate build/test jobs for `/backend` and `/frontend`; deploy to Staging/Production on merge to `main`

## 14. Architecture Decisions Log

| Date | Decision | Justification |
|---|---|---|
| 2026-10-05 | React SPA + ASP.NET Core Web API from the start, no Razor phase
| 2026-10-05 | Explicit backend/frontend separation within a monorepo | Clearer ownership, independent deployability, easier onboarding |
| 2026-10-05 | ASP.NET Core Identity + Duende IdentityServer | Keeps both mandatory course technologies, avoids duplicating user management across two systems; Identity scaffolding covers the "fast setup" need originally sought elsewhere |

---

*This document should evolve as architectural decisions are made or revised. Log significant changes in Section 14 rather than silently overwriting prior decisions.*