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
npm run dev
```

The shared dev instance's publishable key is committed in `frontend/.env.development`
(it is public by design), so no setup is needed. Use `.env.local` (git-ignored)
only to override it with your own Clerk app. Do not set `Clerk:Authority` in
`dotnet user-secrets`: it overrides the committed value and breaks token validation.

## Clerk setup (development instance)

1. In the Clerk dashboard enable sign-up with e-mail + password and e-mail
   verification.
2. Under **Sessions > Customize session token** add the claims
   `{ "email": "{{user.primary_email_address}}", "name": "{{user.full_name}}" }`
   (`name` is optional; the API falls back to the e-mail prefix).
3. Add `http://localhost:5173` to the allowed origins.
4. Copy the publishable key into `frontend/.env.local`
   (`Copy-Item .env.example .env.local`, then set `VITE_CLERK_PUBLISHABLE_KEY`).
5. In `backend/Phineas.Api/appsettings.Development.json` set
   `Clerk:Authority` to your Clerk Frontend API URL
   (`https://<instance>.clerk.accounts.dev`) and add
   `http://localhost:5173` to `Clerk:AuthorizedParties`.

Only the publishable key belongs in the frontend; never put the Clerk secret key
in `.env*` files that are committed.

The API URL defaults to `http://localhost:5131/api/v1`. The API never receives
passwords; `PUT /auth/me` carries only the Clerk session JWT in the
`Authorization` header. Roles are assigned server-side by a Director; sign-up
offers no role choice and the frontend never sends `accountType` or role
metadata.

A user whose profile has no role yet (`roles: []`) is redirected to
`/pending-access`, which shows their name and e-mail, a "Vérifier à nouveau"
button that re-reads the profile, and a sign-out button. As soon as a Director
assigns a role, the user is sent to `/dashboard`. Business routes are wrapped in
`ProtectedRoute`, so a user without a role never sees them. If `PUT /auth/me`
fails (409, 5xx...) the API's `detail` message is shown with a retry button.

## Director user management

A Director assigns roles from **Utilisateurs** (`/users`), reachable from the
sidebar link that only a Director sees:

- `features/users/api.ts`: `GET /users` and `PUT /users/{userId}/role`.
- `features/users/UsersPage.tsx`: one row per profile with e-mail, current role
  label, and an `<select>` offering the three roles.
- A profile with `roles: []` shows "En attente d’accès".
- The sidebar badge counts those profiles: `AppShell` reads `GET /users` and
  filters client-side. It is hidden when the request fails, so a count error
  never breaks navigation.
- Assigning a role refetches the list; the API remains the source of truth for
  roles.
- Failures keep the previous role visible and surface the API `detail`
  (e.g. the 409 "At least one Director must remain.").

The screen adds its copy to `features/users/messages.ts` in French only;
localization is owned separately. Reuse `shared/roles.ts` for role names and
labels rather than duplicating them.

Run the unit tests with `npm test` (Vitest + Testing Library).

### Shared foundation (`src/shared/`)

- `api/useApiClient`: authenticated `get/post/put/del` returning parsed JSON, throwing `ApiError` (Problem Details) on non-2xx or a missing token.
- `api/useApiResource`: loading/error/ready state with abort and `reload` for a data fetch.
- `routing/ProtectedRoute`: layout route (`<Route element={<ProtectedRoute roles={[...]} />}>`); `roles` is UX only, the API enforces authorization.
- `ui/`: `LoadingState`, `ErrorState`, `EmptyState`. `roles.ts`: `RoleName` and labels.
- `useCurrentProfile()` exposes `state`, `reload` and `hasRole(...roles)`.

If the API answers 401 (expired or revoked session) the dashboard signs the user
out and redirects to `/login?expired=1`, which shows "Votre session a expiré".

## Manual verification checklist

- Sign up, verify the e-mail, land on `/dashboard` with the profile loaded.
- Sign out with the user menu, then sign in again.
- Refresh `/dashboard`: the session persists.
- Open `/dashboard` while signed out: redirected to `/login`.
- Network tab: `PUT /auth/me` has only the `Authorization` header as credential.
- Check `/login` and `/signup` at 375 px width: no horizontal scroll.

## Validate

```powershell
npm run lint
npm run build
```

See [`docs/frontend-architecture.md`](docs/frontend-architecture.md) for the
authentication flow and security boundaries.

## Business dashboard

- `shared/layout/AppShell.tsx` : header, role-based navigation (collapsible under 800 px) wrapping protected routes.
- `features/dashboard` : `GET /dashboard` via `useDashboard`, status cards linking to `/vehicles?status=<Status>`, recent changes, role-aware quick actions.
- Hidden actions are UX only; the API enforces authorization.

## Tests and coverage

- `npm test`: runs every Vitest suite once (add `-- --no-file-parallelism` on a machine with little memory).
- `npm run test:ci`: same run with V8 coverage (`coverage/` text and Cobertura) and a JUnit report (`junit.xml`); the `test_frontend` CI job uses it and GitLab reads the total from the job log.
- `src/test/utils.tsx`: `renderWithProviders(ui, { route, roles })` wraps a screen in a `MemoryRouter` and a fake current profile; `createFakeApiClient()` returns mocked `get/post/put/del/postForm/getBlob` for `vi.mock('.../useApiClient')`; `problem(status)` builds an `ApiError`. Tests never call a real API.
