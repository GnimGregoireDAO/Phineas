# Phineas

Phineas is a dealership operations application built with an ASP.NET Core Web
API, PostgreSQL, and a React frontend. The current frontend scope is Clerk
sign-in/sign-up and synchronization of the authenticated user's local profile.
Business screens and API routes are being developed incrementally.

## Architecture

- `backend/Phineas.Domain` contains the domain entities and rules.
- `backend/Phineas.Application` contains use cases and application contracts.
- `Phineas.Infrastructure` contains EF Core persistence and PostgreSQL
  integration.
- `Phineas.Api` composes the layers and exposes the versioned API.
- `frontend` contains the React, TypeScript, and Vite application.
- Clerk owns credentials and sessions. The API validates Clerk JWTs and stores
  local application profiles in PostgreSQL. A new profile has no role until a
  Director assigns one; the first profile created becomes Director.

## Local development

Requirements: .NET 10 SDK, Node.js, Docker Desktop, Supabase CLI, and a Clerk
application configured for local development.

1. Start local Supabase from the repository root:

   ```powershell
   supabase start
   ```

2. Local API settings are in
   `Phineas.Api/appsettings.Development.json`: it is configured for the
   local Supabase database and the current Clerk development issuer. Do not put
   production secrets in this file.

3. Configure and start the frontend:

   ```powershell
   cd frontend
   Copy-Item .env.example .env.local
   npm install
   npm run dev
   ```

   Set `VITE_CLERK_PUBLISHABLE_KEY` in `.env.local`.

4. Start the API from `Phineas.Api`:

   ```powershell
   dotnet run
   ```

   In Development, the API applies EF Core migrations at startup. Its OpenAPI
   document is available at `/openapi/v1.json`, and the SignalR hub is served at
   `/hubs/vehicle-status` (see [Real-time hub](docs/api/realtime.md)).

## Authentication API

- `PUT /api/v1/auth/me` creates or synchronizes the profile from signed Clerk
  token claims (no request body).
- `GET /api/v1/auth/me` returns the authenticated user's synchronized profile.
- `PUT /api/v1/users/{userId}/role` assigns a role (Director only); the
  Director does it from the **Utilisateurs** screen, and the sidebar badge shows
  how many profiles still await a role.

The API never accepts or stores passwords, and never grants a role because the
client asked for it. Roles live in the local database; a new user has no role
until a Director assigns one (the first user created becomes Director).

## Verification commands

Run all three checks before opening a merge request (CI runs the same ones):

```bash
# Backend
dotnet build Phineas.slnx
dotnet format Phineas.slnx --verify-no-changes
dotnet test Phineas.slnx

# Backend tests that need PostgreSQL (unit tests run without any setup)
PHINEAS_TEST_CONNECTION="Host=localhost;Port=54322;Database=postgres;Username=postgres;Password=postgres;SSL Mode=Disable" \
  dotnet test Phineas.slnx

# Line coverage (Cobertura) and the Application/Domain summary used by CI
dotnet test Phineas.slnx --collect:"XPlat Code Coverage" --results-directory TestResults
python3 scripts/coverage_summary.py TestResults Phineas.Application Phineas.Domain

# Frontend
npm run lint --prefix frontend
npm run build --prefix frontend
npm test --prefix frontend
```

`Phineas.Tests/Api/*` are acceptance tests: they boot the real API on a TestServer
against a temporary PostgreSQL database and authenticate with a test handler, so they
need no Clerk credentials and no Internet access. Each run creates and drops its own
`phineas_api_test_*` database.

## Documentation

- [Backend architecture](backend/docs/architecture.md)
- [Frontend architecture](frontend/docs/frontend-architecture.md)
- [OpenAPI contract](docs/api/openapi.yml)
- [Real-time vehicle status hub](docs/api/realtime.md)
- [Project overview](docs/analysis/overview.md)
- [Requirements](docs/analysis/requirements.md)
- [Use cases](docs/analysis/use-cases.md)
- [Architecture diagram](docs/diagrams/architecture-diagram.md)
- [AI assistant architecture and delivery plan](docs/ai-assistant-architecture.md) ([PDF](docs/ai-assistant-architecture.pdf); [editable flow](docs/ai-assistant-flow.mmd))
- [Class diagram](docs/diagrams/class-diagram.md)
- [Entity-relationship diagram](docs/diagrams/ERD-diagram.md)
- [Backend Clean Architecture Playbook](docs/architecture/backend-playbook.md)
