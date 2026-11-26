# Frontend Architecture — Phineas

## 1. Purpose and current scope

The frontend is a standalone React single-page application under `/frontend`.
It uses React, TypeScript, Vite, React Router, and Clerk's current React SDK.
Implemented routes:

- `/login`: Clerk sign-in
- `/signup`: Clerk self-service sign-up for initial application onboarding
- `/dashboard`: authenticated profile dashboard
- `/pending-access`: shown while the local profile has no role yet

Business screens are intentionally left for future work. After Clerk
authenticates a user, the frontend synchronizes the signed claims with the API
at `PUT /api/v1/auth/me`; the profile is then shown with its server-side role.

## 2. Authentication flow

1. `ClerkProvider` is initialized with `VITE_CLERK_PUBLISHABLE_KEY`.
2. Clerk handles the sign-in/sign-up form, credentials, email verification,
   and session lifecycle. The frontend does not collect or post passwords to
   the Phineas API.
3. After sign-in, the frontend obtains a Clerk session JWT using `getToken()`.
4. On sign-up, the profile is created without any role.
5. The frontend sends `PUT /api/v1/auth/me` with the JWT in the
   `Authorization: Bearer` header only; no role or account type is sent.
   Clerk `sub`, email, and name are read only from the verified token.
6. The API validates the token, creates or updates the local profile and
   returns `201 Created` (new) or `200 OK` (existing). Roles are assigned
   later by a Director through `PUT /api/v1/users/{userId}/role`.
7. The dashboard displays the synchronized profile and role. A failed
   API request is shown as an error, not as a successful profile creation.
   A profile without a role is redirected to `/pending-access`.

Configure Clerk to allow public sign-up during the initial onboarding phase
and verify email addresses. Configure its session token to include signed
`email` and optional `name` claims. The backend derives identity from those
signed claims; authorization stays in the local database.

## 3. Environment

Create `frontend/.env.local` from `.env.example`:

```dotenv
VITE_CLERK_PUBLISHABLE_KEY=pk_test_replace_with_your_clerk_publishable_key
VITE_API_BASE_URL=http://localhost:5131/api/v1
```

The publishable key and API URL are public browser configuration. Never put a
Clerk secret key, Supabase database credential, or other private secret in
frontend code or a `VITE_*` variable.

Without a Clerk publishable key, the app displays a configuration message
instead of silently showing a non-functional mock sign-in form.

## 4. Structure

```text
frontend/
  src/
    features/
      auth/
        AuthLayout.tsx
        DashboardPage.tsx
        LoginPage.tsx
        SignupPage.tsx
        clerkAppearance.ts
    App.tsx
    App.css
    index.css
    main.tsx
```

`features/auth` owns the authentication UI and profile-sync status. Shared
business components and API clients should be added when those features are
implemented; the current frontend has no business screens or simulated data.

## 5. Route and API contract

| Frontend route | Identity provider | Phineas API |
|---|---|---|
| `/login` | Clerk sign-in | Synchronizes the profile after sign-in |
| `/signup` | Clerk public sign-up | Synchronizes the profile after sign-up |
| `/dashboard` | Authenticated profile dashboard | Shows the user's name and role |
| `/pending-access` | Authenticated profile without a role | Re-reads the profile once a role is granted |
| `/` | Redirect to `/login` | None |

The frontend uses `VITE_API_BASE_URL` as the API prefix. The current local
default is `http://localhost:5131/api/v1`, matching the ASP.NET launch profile.
The backend allows only explicitly configured CORS origins.

## 6. Security

- Clerk is the only owner of passwords and authentication sessions.
- The frontend cannot choose the Clerk subject or email, and it never sends a
  role: roles live in PostgreSQL and are attached to the principal on every
  request by `RoleClaimsTransformation`.
- Sign-up therefore grants no access: the profile starts with no role and lands
  on `/pending-access` until a Director assigns one.
- The API validates the JWT signature, issuer, and authorized-party (`azp`)
  origin. CORS is an additional browser boundary, not an authorization
  mechanism.
- Role checks, data access, and sensitive-document audit logging belong in the
  backend. Hiding a frontend action is never an authorization control.
- Session tokens are requested from Clerk at runtime and sent only to the
  configured HTTPS API outside local development.

## 7. Development and verification

```powershell
cd frontend
npm install
Copy-Item .env.example .env.local
npm run dev
npm run lint
npm run build
```

The API and Supabase local stack must be running for profile synchronization.
The Clerk publishable key, Clerk issuer, session claims, and authorized-party
origins must match the Clerk application configuration.

## 8. Related documentation

- [Backend architecture](../../backend/docs/architecture.md)
- [Project overview](../../docs/analysis/overview.md)
- [Requirements](../../docs/analysis/requirements.md)
- [Use cases](../../docs/analysis/use-cases.md)
- [OpenAPI contract](../../docs/api/openapi.yml)
