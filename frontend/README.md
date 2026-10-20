# Phineas Frontend

The frontend is a React single-page application built with TypeScript, Vite,
and React Router. It currently contains only the login and sign-up screens.

## Requirements

- Node.js 20.19+ or 22.12+
- npm

## Run locally

```powershell
cd frontend
npm install
npm run dev
```

Open the local URL printed by Vite. The login and sign-up forms are UI
placeholders: authentication is not connected and no credentials are sent.
Staff accounts are intended to be invitation-only; public sign-up is disabled
by the project requirements.

## Validate

```powershell
npm run lint
npm run build
```

See [`../docs/frontend-architecture.md`](/frontend/docs/frontend-architecture.md) for
the architecture and the planned authentication integration.
