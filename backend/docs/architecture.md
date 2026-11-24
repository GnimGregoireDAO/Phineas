# Backend Architecture — Phineas

## 1. Architecture overview

Phineas is a decoupled monorepo application. The React single-page frontend
authenticates through Clerk and consumes the ASP.NET Core Web API over HTTPS.
The API persists business data and local user profiles in PostgreSQL through
Entity Framework Core and Npgsql.

The backend follows Clean Architecture:

- **Domain** contains business entities and has no dependency on frameworks or
  persistence.
- **Application** defines use cases, contracts, and DTOs.
- **Infrastructure** implements persistence and repositories.
- **API** composes the layers, validates Clerk JWTs, and exposes HTTP endpoints.

## 2. Component diagram

```mermaid
graph LR
    Staff["Staff member"] --> React["React SPA"]
    React -->|Sign in / sign up| Clerk["Clerk"]
    Clerk -->|Session JWT| React
    React -->|Bearer JWT: REST + SignalR| API["ASP.NET Core API"]
    API -->|Validate issuer, signature, azp| Clerk
    API --> App["Phineas.Application"]
    App --> Domain["Phineas.Domain"]
    App -.->|Repository contracts| Infra["Phineas.Infrastructure"]
    Infra -->|EF Core / Npgsql| DB[("Supabase local PostgreSQL")]
    API -.->|Development profile fixtures| Infra
```

Clerk owns credentials, sessions, email verification, password recovery, and
sign-in. The API never receives or stores passwords. A Clerk-authenticated
`PUT /api/v1/auth/me` synchronizes the current user's signed identity claims
with the local `app_users` table.

## 3. Projects and responsibilities

| Project | Responsibility |
|---|---|
| `Phineas.Api` | Minimal API endpoints, Clerk JWT validation, CORS, OpenAPI, error handling, application startup |
| `Phineas.Application` | User-profile use case, DTOs, service and repository contracts |
| `Phineas.Domain` | Plain C# entities, relationships, enums, and business rules |
| `Phineas.Infrastructure` | PostgreSQL `DbContext`, EF Core mappings, migrations, repositories, development fixtures |
| `Phineas.Tests` | Unit and integration tests |

There is no ASP.NET Identity or Duende identity server in this flow. Clerk is
the identity provider; `AppUser` is a local profile and audit-history anchor,
not a credential store.

### Authentication feature layout

Authentication code is grouped by responsibility within each Clean Architecture
project:

| Path | Responsibility |
|---|---|
| `Phineas.Api/Endpoints/Authentication` | HTTP route mapping and Clerk-claim extraction |
| `Phineas.Api/Middleware` | API-wide exception-to-Problem-Details mapping |
| `Phineas.Application/Users/DTOs` | Use-case inputs and outputs |
| `Phineas.Application/Users/Interfaces` | Application service, persistence, and development-seeder contracts |
| `Phineas.Application/Users/Services` | Profile synchronization and application rules |
| `Phineas.Application/Users/Exceptions` | Application-level profile conflict |
| `Phineas.Infrastructure/Persistence` | EF Core context and entity mappings |
| `Phineas.Infrastructure/Persistence/Repositories` | EF Core repository implementations |
| `Phineas.Infrastructure/Persistence/Seeders` | Development-only fixture seeding |
| `Phineas.Infrastructure/Migrations` | EF Core schema migrations and model snapshot |

The API depends on application contracts, while infrastructure implements the
repository contracts. HTTP endpoints remain thin: they validate/extract
authenticated claims, invoke the application service, and map the result to an
HTTP response.

## 4. Authentication and profile synchronization

### Sign-up and sign-in

1. The React frontend uses Clerk's hosted React components for `/signup` and
   `/login`. Initial Clerk self-service sign-up is enabled so the team can
   bootstrap the application.
2. Clerk verifies the user and issues a signed session JWT. The JWT carries no
   role: Clerk authenticates, the local database authorizes.
3. The frontend sends the JWT to `PUT /api/v1/auth/me` with no body.
4. The API validates the signature and issuer using Clerk's HTTPS discovery
   metadata, validates the `azp` claim against configured frontend origins, and
   reads `sub`, `email`, and optional `name` claims.
5. The application service creates or updates the local profile by the
   immutable Clerk subject. A new profile has no role ("pending access"),
   except the first profile created while no Director exists, which becomes
   Director (serialized by a PostgreSQL advisory lock).
6. The endpoint returns `201 Created` for a new local profile and `200 OK` for
   an existing profile. `GET /api/v1/auth/me` reads the synchronized profile.

Configure a Clerk session-token template to include signed `email` and `name`
claims. Configure Clerk to verify email addresses during sign-up. The API
rejects tokens that lack the required subject or email claim.

### Server-side authorization

- `RoleClaimsTransformation` adds one `role` claim per database role to the
  authenticated principal on each request.
- Policies in `Program.cs` (`DirectorOnly`, `DirectorOrSalesAdvisor`, `Any`)
  use those claims; the fallback policy requires an authenticated user.
- `PUT /api/v1/users/{userId}/role` (Director only) is the only way to change a
  role. Errors: `400` unknown role, `404` unknown user, `409` last Director
  or a Director removing their own role. Assignments take the same advisory
  lock as the bootstrap so concurrent requests cannot remove the last Director.
- `GET /api/v1/users` (Director only) lists users with their roles.
- Bootstrap: a new profile whose email is in `Bootstrap:DirectorEmails`
  becomes Director; otherwise the first profile created while no Director
  exists does. Everyone else starts with no role.
- `RoleClaimsTransformation` ignores any `role` claim sent in the token and
  grants no role to inactive users.
- Unauthenticated callers receive `401`; authenticated callers without the
  required role receive `403`.

### Configuration

- Development connection string, Clerk issuer, CORS origins, and authorized
  parties are configured in `Phineas.Api/appsettings.Development.json` for the
  local environment. Keep production credentials in a secret store.
- `Clerk:Authority` is the exact issuer URL for the Clerk instance.
- `Clerk:AuthorizedParties` and `Cors:AllowedOrigins` contain approved frontend
  origins (the development configuration includes `http://localhost:5173`).
- The frontend uses `VITE_CLERK_PUBLISHABLE_KEY` and
  `VITE_API_BASE_URL`. These values are visible in the browser bundle; never
  place a Clerk secret key or database credential in a `VITE_*` variable.

## 5. Persistence and domain mapping

`PhineasDbContext` lives in Infrastructure. EF Core uses PostgreSQL with
snake_case table and column names. `Transaction` and `Document` use table-per-
type inheritance. The model also enforces unique Clerk IDs and emails, unique
vehicle QR codes, unique installment numbers per financing transaction, and
the requirement that a document be attached to at least one parent record.

The API applies database migrations automatically in Development only. Other
environments must apply migrations as a deployment step.

## 6. Development seed data

The initial migration seeds the reference roles `Director`, `SalesAdvisor`,
and `MechanicPreparer`. The development fixture seeder covers every concrete
domain entity other than `AppUser` and runs after an authenticated Clerk
profile is synchronized. It uses that real profile for required creator and
audit foreign keys; it never creates a fake user. The fixture set is inserted
once in Development and is not run in other environments. Abstract base
classes (`Transaction` and `Document`) have no standalone rows.

## 7. Error handling and API conventions

- MVC controllers are grouped under `/api/v1`.
- API responses use dedicated immutable DTOs, not EF Core entities.
- Expected validation failures return `400 Bad Request`; duplicate data returns
  `409 Conflict`; unauthenticated requests return `401 Unauthorized`.
- Error responses use RFC 7807 Problem Details. Unexpected exceptions are
  logged by ASP.NET Core's exception middleware and are not converted into
  success-shaped responses.
- The built-in ASP.NET Core OpenAPI document is available at
  `/openapi/v1.json` in Development.

The current authentication routes are:

| Method | Route | Purpose |
|---|---|---|
| `PUT` | `/api/v1/auth/me` | Create or synchronize the authenticated Clerk profile |
| `GET` | `/api/v1/auth/me` | Read the synchronized local profile |

There is deliberately no API password-login route. Clerk owns the login.

## 8. Local setup

Start the Supabase local stack from the repository root:

```powershell
supabase start
```

The local connection string, Clerk issuer, CORS origin, and authorized party are configured in `backend/Phineas.Api/appsettings.Development.json`. The API applies its EF Core migrations on startup in Development. In another terminal, configure the frontend:

```powershell
cd frontend
Copy-Item .env.example .env.local
```

Set the Clerk publishable key in `.env.local`, then run `npm run dev`. Never
commit `.env.local` or secrets.

## 9. Related documentation

- [Frontend architecture](../../frontend/docs/frontend-architecture.md)
- [Project overview](../../docs/analysis/overview.md)
- [Requirements](../../docs/analysis/requirements.md)
- [Use cases](../../docs/analysis/use-cases.md)
- [OpenAPI contract](../../docs/api/openapi.yml)
- [Class diagram](../../docs/diagrams/class-diagram.md)
- [Entity-relationship diagram](../../docs/diagrams/ERD-diagram.md)

# Client data and Québec Law 25

## Data collected

| Field | Required | Purpose |
|---|---|---|
| Name | Yes | Identify the client in sales and financing files |
| E-mail | Yes | Contact the client; unique per client |
| Phone | No | Optional contact channel |
| Address | No | Needed only for financing or sale contracts |

No other personal information is stored on the client record.

## Minimisation rules

- List endpoints return `ClientSummaryResponse` (id, name, e-mail) only; phone and address are returned by the detail endpoint.
- Only Director and Sales Advisor roles can read or change client records; Mechanic/Preparer receives 403.
- E-mail and phone are never written to logs and never placed in a URL path. Search text typed by staff is the only client data sent in a query string.
- E-mail addresses are stored trimmed and lower-cased so that the uniqueness rule cannot be bypassed by case.

## Decisions

- E-mail is unique per client (`ix_clients_email`); a duplicate returns 409.
- Data in transit is protected by TLS; the database is not publicly reachable.