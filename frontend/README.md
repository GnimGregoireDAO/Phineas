# Phineas Frontend

React, TypeScript, Vite, React Router, and Clerk SPA. The current scope is
limited to Clerk sign-in, public sign-up for initial onboarding, and
synchronizing the signed-in Clerk profile with the API.

## Requirements

- Node.js 20.19+ or 22.12+
- npm
- A Clerk application configured with sign-up enabled and a session-token
  template that includes `email` and optional `name` claims

## Run locally

```powershell
cd frontend
npm install
Copy-Item .env.example .env.local
```

Set `VITE_CLERK_PUBLISHABLE_KEY` in `.env.local`, then run:

```powershell
npm run dev
```

The API URL defaults to `http://localhost:5131/api/v1`. Local database and
Clerk issuer settings are in
`backend/Phineas.Api/appsettings.Development.json`. Account type is stored in
Clerk user metadata on sign-up, then validated and persisted by the API. The
API never receives passwords. Public sign-up currently lets users select any
role, including Director; replace this policy before production.

## Validate

```powershell
npm run lint
npm run build
```

See [`docs/frontend-architecture.md`](docs/frontend-architecture.md) for the
authentication flow and security boundaries.
