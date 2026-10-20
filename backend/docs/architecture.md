# Backend Architecture — Phineas

> Related documents: [`overview.md`](../overview.md) · [`requirements.md`](./requirements.md) · [`data-model.md`](../database/data-model.md) · [`component-diagram.md`](./component-diagram.md)

---

## 1. Architecture Style

Phineas is built as a **decoupled architecture** with two independent codebases:
- A **backend**: an ASP.NET Core Web API solution, exposing all business operations as REST endpoints
- A **frontend**: a standalone React single-page application, consuming the API over HTTPS

The two do not share code and communicate exclusively through HTTP (REST + SignalR). There is no server-rendered UI (Razor). Authentication is delegated to **Clerk**, an external identity service.

## 2. Repository Structure

Both codebases live in the same Git repository (monorepo), under clearly separated top-level folders.

```
/phineas
  /backend                    → ASP.NET Core solution (see Section 5)
  /frontend                   → React application (see Section 5)
  /docs                       → Project documentation (this folder)
  .gitlab-ci.yml
```

## 3. High-Level Diagram

```mermaid
graph LR
    React["React SPA<br/>(frontend)"] -->|Sign-in / sign-up UI| Clerk["Clerk<br/>(authentication service)"]
    Clerk -->|session JWT| React
    React -->|REST + Bearer JWT over HTTPS| API["ASP.NET Core Web API<br/>(backend)"]
    API -->|"validates JWT via JWKS"| Clerk
    Clerk -.->|"webhooks: user created or updated"| API
    API --> EF["Entity Framework Core"]
    EF --> DB[("PostgreSQL")]
    API --> SignalR["SignalR Hub<br/>(VehicleStatusHub)"]
    SignalR -.->|real-time push| React
    API -->|HTTPS| AI[["External AI API"]]
```

## 4. Layers

### Backend (`/backend`)

| Layer | Technology | Responsibility |
|---|---|---|
| API | ASP.NET Core Web API | REST endpoints, Swagger/OpenAPI, Clerk JWT validation, authorization policies, Clerk webhook endpoint |
| Application | C# services layer | Business use cases, orchestration, validation |
| Domain | Plain C# | Entities and business rules, no external dependencies |
| Infrastructure | EF Core + Npgsql | ORM, migrations, repositories, SignalR hub, AI API client |
| Persistence | PostgreSQL | Relational storage |

### Frontend (`/frontend`)

| Layer | Technology | Responsibility |
|---|---|---|
| UI | React (Vite + TypeScript) | Login and invitation-based sign-up screens (current frontend scope) |
| Auth | Clerk React SDK (planned) | Sign-in, invitation-based account setup, session handling, token retrieval |
| State / Data | React Query (or similar) | API calls and caching |
| Real-time | SignalR JS client | Subscribes to `VehicleStatusHub` |
| i18n | `react-i18next` | FR/EN/ES |

### Domain vs Application

- **`Domain`**: entities (`Vehicle`, `Document`, `Listing`...), enums, value objects, domain exceptions, and rules that belong to an object (e.g. the vehicle status transitions of RG-01). No dependency on EF Core, ASP.NET Core or the database.
- **`Application`**: orchestrates use cases (e.g. `VehicleService.UpdateStatusAsync()`), holds DTOs, validation, and the interfaces it needs (`IVehicleRepository`, `IListingGenerator`, `ICurrentUser`).

Rules about **who may do what** (RG-02, RG-03) are authorization concerns and live in the API/Application layer, not in the entities.

## 5. Project Structure

```
/backend
  /Phineas.Api                → Controllers, Program.cs, Swagger, JWT auth, Clerk webhook endpoint
  /Phineas.Application        → Services, DTOs, validation (FluentValidation), interfaces
  /Phineas.Domain             → Entities, enums, domain exceptions (no external dependencies)
  /Phineas.Infrastructure     → EF Core DbContext, migrations, repositories, SignalR hub, AI client
  /Phineas.Tests              → Unit and integration tests

/frontend
  /src
    /features/auth            → Login and sign-up screens (current scope)
    /shared                   → Shared components, hooks, API client (future)
```

> There is no `Phineas.Identity` project: user accounts, credentials, sessions and 2FA are handled by Clerk.
>
> Frontend structure, current implementation status and integration guidance:
> [`../../docs/frontend-architecture.md`](/frontend/docs/frontend-architecture.md).

## 6. Authentication & Authorization (Clerk)

> The instructor approved Clerk in place of ASP.NET Core Identity + Duende IdentityServer (2026-10-09)
**Flow**
1. The React app uses the Clerk SDK for sign-in; Clerk returns a session JWT.
2. React sends the JWT as `Authorization: Bearer <token>` on every API call (and on the SignalR connection).
3. The API validates the token with `AddJwtBearer`, using Clerk's issuer and JWKS endpoint (no shared secret in the API).
4. Authorization policies read the **role claim** and enforce RBAC.

**Roles**
- `Director`, `SalesAdvisor`, `MechanicPreparer` are stored in Clerk user metadata and exposed as a claim in the session token (custom session claims).
- Accounts are created by the Director (invitation from Clerk dashboard/API); public sign-up is disabled, consistent with `use-cases.md`.

**2FA**
- Enabled through Clerk, required at minimum for `Director` and any role with access to financial documents (`requirements.md` section 8).

**Local user table**
- Domain entities reference users by their Clerk ID (`ClerkUserId`, string). A minimal `AppUser` table (ClerkUserId, display name, role, preferred language) is kept in PostgreSQL and synced through Clerk **webhooks** (`user.created`, `user.updated`, `user.deleted`). This keeps audit trails and history readable even if Clerk is unreachable.
- Webhook requests must be verified with Svix signatures.

**RBAC**
- `[Authorize(Roles = "...")]` or named policies on controllers/endpoints, matching `requirements.md` (RG-02, RG-03).

## 7. API Design

- Resource-based routes, URL versioning (`/api/v1/...`):
  - `GET/POST /api/v1/vehicles`, `GET/PUT/DELETE /api/v1/vehicles/{id}`
  - `POST /api/v1/vehicles/{id}/status`
  - `GET/POST /api/v1/documents`
  - `POST /api/v1/listings/generate`
  - `POST /api/v1/transactions/{id}/approve` / `/reject`
  - `POST /api/v1/webhooks/clerk` (anonymous, signature-verified)
- Swagger/OpenAPI at `/swagger` in development only
- Standard HTTP status codes and a consistent error shape:
  ```json
  { "error": "ValidationError", "message": "One or more fields are invalid.",
    "details": [ { "field": "mileage", "issue": "must be a positive number" } ] }
  ```

## 8. Real-Time Communication (SignalR)

- Hub `VehicleStatusHub` at `/hubs/vehicle-status`, authenticated with the same Clerk JWT (passed as `access_token` query parameter for WebSockets)
- Flow: status update → API persists via EF Core → `SendAsync("VehicleStatusChanged", payload)` → React dashboards update instantly
- Automatic reconnect with a "reconnecting" indicator; no polling

## 9. Data Access

- EF Core Code-First with migrations, PostgreSQL via `Npgsql.EntityFrameworkCore.PostgreSQL`
- Entities, relationships and cardinalities: see [`data-model.md`](../database/data-model.md)
- Repository interfaces in `Application`, implementations in `Infrastructure`

## 10. External Integrations

| Integration | Purpose | Notes |
|---|---|---|
| Clerk | Authentication, accounts, 2FA | Approved by instructor; webhooks + JWT validation |
| AI API | Vehicle listing generation | Provider TBD; called server-side only to keep keys off the frontend |

## 11. Security Considerations

- HTTPS/TLS everywhere, HSTS in production
- CORS restricted to the frontend origin(s)
- Financial documents: role-restricted and every access logged (RG-04)
- Secrets (PostgreSQL connection string, Clerk secret key, Clerk webhook signing secret, AI API key) in .NET User Secrets (dev) and environment variables (prod/CI), never committed
- Law 25: data minimization; note that Clerk is a third-party processor storing identity data, to be mentioned in the privacy section of the final report

## 12. Localization (FR/EN/ES)

- Backend: ASP.NET Core localization (`.resx`) for server-generated messages
- Frontend: `react-i18next`; Clerk components also support localization
- Preferred language stored in the `AppUser` table / Clerk metadata — to confirm with the client (Q4 in `requirements.md`)

## 13. Deployment

- Backend: Docker container
- Frontend: static hosting on Cloudflare
- Database: managed PostgreSQL on Supabase for production
- CI/CD: GitLab CI with separate build/test jobs for `/backend` and `/frontend`

## 14. Architecture Decisions Log

| Date | Decision | Justification |
|---|---|---|
| 2026-10-05 | React SPA + ASP.NET Core Web API from the start, no Razor phase
| 2026-10-05 | Explicit backend/frontend separation in a monorepo | Clear ownership, independent deployability |
| 2026-10-09 | Clerk instead of ASP.NET Core Identity + Duende IdentityServer | Faster delivery; **approved by the instructor** |
| 2026-10-05 | PostgreSQL instead of SQL Server |

---

*Log significant changes in Section 14 rather than silently overwriting prior decisions.*
