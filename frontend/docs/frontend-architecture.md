# Frontend Architecture — Phineas

## 1. Purpose and status

The frontend is a standalone React single-page application in `/frontend`. It
is kept separate from the ASP.NET Core backend and will communicate with it
through HTTPS APIs.

The current implementation is intentionally limited to two screens:

- `/login`: staff sign-in form
- `/signup`: account creation form

The forms are presentation-only. They do not authenticate users, create
accounts, or send credentials. Authentication is documented as a future
integration with Clerk. The signup screen does not enable public registration;
staff accounts are intended to be created by a director through invitations,
as stated in the use cases and backend architecture.

## 2. Technology

| Area | Current choice | Responsibility |
|---|---|---|
| UI | React | Render the login and sign-up pages |
| Language | TypeScript | Type-safe frontend code |
| Development and build | Vite | Local development server and static production bundle |
| Routing | React Router | Navigate between `/login` and `/signup` |
| Authentication | Not connected | Clerk integration is planned |
| API and data | Not connected | No backend requests are made |

## 3. Project structure

```text
frontend/
  src/
    features/
      auth/
        LoginPage.tsx
        SignupPage.tsx
    App.tsx
    App.css
    index.css
    main.tsx
  public/
```

Authentication-specific page code belongs in `features/auth/`. Shared visual
styles currently live in `App.css` and `index.css`; additional shared
components should be introduced when future screens need them.

## 4. Routes and behavior

| Route | Page | Behavior |
|---|---|---|
| `/` | Redirect | Redirects to `/login` |
| `/login` | Login | Collects an email and password in the browser only |
| `/signup` | Sign up | Collects a name, email and password in the browser only |
| Any other route | Redirect | Redirects to `/login` |

The forms perform basic native browser validation but have no authentication
side effects. Submitting either form displays a notice that the feature is not
configured yet. Do not display a successful login or account creation until an
identity provider has actually confirmed it.

## 5. Planned authentication integration

The backend architecture records Clerk as the approved identity provider. When
authentication is implemented:

1. Add the official Clerk React SDK and configure the public publishable key
   through a frontend environment variable.
2. Use Clerk's sign-in flow for `/login`.
3. Configure staff account creation as invitation-only; public sign-up remains
   disabled unless project requirements change.
4. Use Clerk's authenticated session to obtain a JWT for API requests.
5. Keep authorization, role checks, financial-document access controls and
   audit logging in the backend. Frontend visibility is not a security
   boundary.
6. Never place Clerk secret keys, database credentials, AI keys or other
   private secrets in browser code or `VITE_*` variables.

Clerk's sign-up page should therefore support invited staff joining the
organization, rather than enabling unrestricted public account creation.

## 6. Local development

From the repository root:

```powershell
cd frontend
npm install
npm run dev
npm run lint
npm run build
```

The production build is a static frontend bundle. The current login and
sign-up screens can be developed without a running backend or Clerk project.

## 7. Related documentation

- [Backend architecture](/backend/docs/architecture.md)
- [Requirements](/docs/analysis/requirements.md)
- [Use cases](/docs/analysis/use-cases.md)
- [API contract](/docs/api/openapi.yml)
