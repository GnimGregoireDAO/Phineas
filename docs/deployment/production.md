# Production configuration

## Topology

| Part | Host | Notes |
|---|---|---|
| Frontend (React/Vite) | Cloudflare Pages | Static build, `https://<frontend-host>` |
| API (ASP.NET Core) | Heroku, app `phineas-api` (plan Basic, 7$/mois) | No Dockerfile: buildpack .NET; internal port via `$PORT` env var; HTTPS forced by Heroku |
| Database | Managed PostgreSQL | Distinct database per environment |
| Documents | Supabase Storage private bucket through its S3 API (`DocumentStorage__Provider=S3`); the local fallback while `Provider=Local` | Provider decided in #57 |
| Authentication | Clerk production instance | Distinct from the development instance |

## Environments

| Environment | API | Database | Clerk |
|---|---|---|---|
| Development | `dotnet run`, local Supabase | Local Postgres (port 54322) | Development instance |
| Staging (optional) | Heroku app `phineas-api-staging` | Staging database | Development instance |
| Production | Heroku app `phineas-api` | Production database | Production instance |

## Variables

| Name | Where it is stored | Secret |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | Heroku config var | Yes |
| `Clerk__Authority` | Heroku config var | No |
| `Clerk__AuthorizedParties__0` | Heroku config var | No |
| `Cors__AllowedOrigins__0` | Heroku config var (`https://<frontend-host>`) | No |
| `Bootstrap__DirectorEmails__0` | Heroku config var | Yes (personal data) |
| `ListingGenerator__Provider` | Heroku config var (`Http` default, or `Ollama` for a local free model) | No |
| `ListingGenerator__Enabled` | Heroku config var | No |
| `ListingGenerator__BaseUrl` | Heroku config var | No |
| `ListingGenerator__Model` | Heroku config var | No |
| `ListingGenerator__ApiKey` | Heroku config var (required only when `Provider=Http`) | Yes |
| `DocumentStorage__Provider`, `DocumentStorage__LocalRootPath` | `backend/Procfile` (override `Provider` with a Heroku config var to switch to `S3`) | No |
| `DocumentStorage__S3__ServiceUrl`, `DocumentStorage__S3__Region`, `DocumentStorage__S3__Bucket` | Heroku config var | No |
| `DocumentStorage__S3__AccessKeyId`, `DocumentStorage__S3__SecretAccessKey` | Heroku config var | Yes |
| `HEROKU_API_TOKEN` | GitLab CI/CD variable, protected and masked | Yes |
| `CLOUDFLARE_API_TOKEN` | GitLab CI/CD variable, protected and masked | Yes |
| `VITE_CLERK_PUBLISHABLE_KEY` | Cloudflare Pages build variable | No (public key) |
| `VITE_API_BASE_URL` | Cloudflare Pages build variable (`https://<api-host>/api/v1`) | No |

The frontend only receives the two `VITE_*` values. No secret is ever placed in a `VITE_*` variable, in `appsettings*.json` or in git.

Setting the API secrets (values between angle brackets are placeholders):

    heroku config:set --app phineas-api ConnectionStrings__DefaultConnection="<connection string>" Clerk__Authority="https://<clerk-production-domain>" Clerk__AuthorizedParties__0="https://<frontend-host>" Cors__AllowedOrigins__0="https://<frontend-host>" Bootstrap__DirectorEmails__0="<first director e-mail>"

Production requires `DocumentStorage__Provider=S3` and valid `DocumentStorage__S3__ServiceUrl`,
`DocumentStorage__S3__Bucket`, `DocumentStorage__S3__AccessKeyId` and
`DocumentStorage__S3__SecretAccessKey` configuration. Startup fails with a configuration
validation error if the provider is Local, missing, or incomplete. Keep the S3 credentials
in Heroku config vars; never commit them.

## Assistant inventory search

The inventory assistant and AI listing generation are disabled in production in this
version. The API forces both provider flags off in the Production environment, and the
frontend build sets `VITE_AI_FEATURES_ENABLED=false`; the interface displays an
unavailability dialog and keeps manual listing edits available. Do not re-enable either
feature until the server is available and the team has approved the information processing,
provider privacy, and role/field access.

| Name | Where it is stored | Secret / constraint |
|---|---|---|
| `AssistantSearch__Endpoint` | Heroku config var | Remote endpoints must use HTTPS; never expose Ollama directly |
| `AssistantSearch__Model` | Heroku config var (`qwen2.5:3b` default) | No |
| `AssistantSearch__BasicAuthUsername`, `AssistantSearch__BasicAuthPassword` | Heroku config vars | Yes; required for a remote HTTPS provider |
| `AssistantSearch__AllowedRoles__0` and subsequent entries | Heroku config vars | Configure only after the role-field matrix is approved |
| `AssistantSearch__AuditRetentionDays` | Heroku config var (`90` default) | Validated range: 1–3650 days |
| `AssistantSearch__AuditPolicyApproved` | Heroku config var | Keep false until the audit policy is approved |

Audit cleanup runs once at startup and then daily only when
`AssistantSearch__AuditPolicyApproved=true`; it deletes audit events older than the configured
retention period. Confirm the audit-table migration is applied and the retention policy is
approved before enabling cleanup in production. Provider privacy approval is a separate gate.

## Database migrations

`Phineas.Api/appsettings.Production.json` enables `Database:ApplyMigrationsOnStartup`.
The API applies pending Entity Framework migrations before serving requests, including the
messaging schema migration. A migration failure prevents the API from starting and should
fail the deployment smoke test. Verify the migration behavior in a non-production
environment and keep a recoverable database backup before production releases.

## Health checks

| Path | Meaning | Authentication |
|---|---|---|
| `/health/live` | The process answers (no dependency checked) | Anonymous |
| `/health/ready` | The process answers and PostgreSQL is reachable | Anonymous |

Both are declared in `backend/Program.cs` (mapped via `app.MapHealthChecks`). They return only `Healthy`, `Degraded` or `Unhealthy`, never details.

## Clerk

- Production instance issuer: copy it into `Clerk__Authority`.
- Authorized parties and allowed origins: only `https://<frontend-host>`.
- The publishable key of the production instance goes into `VITE_CLERK_PUBLISHABLE_KEY` on Cloudflare Pages.

## CORS and DNS

- `Cors__AllowedOrigins__0` lists the exact frontend origin, with no wildcard.
- The API host is the Heroku domain (`phineas-api.herokuapp.com`) or a custom domain configured in Heroku.
- The frontend host is the Cloudflare Pages domain or a custom domain configured in Cloudflare.

## Validation checklist (non-production first)

1. `dotnet publish Phineas.Api --configuration Release --no-restore` succeeds from the **repository root**.
2. `heroku local` starts the API locally and `/health/live` / `/health/ready` return 200.
3. `GET https://<api-host>/api/v1/auth/me` without a token returns 401 Problem Details.
4. Signing in from the Cloudflare preview reaches the dashboard (CORS and Clerk accepted).
5. A request from another origin is refused by CORS.
6. Uploading then downloading a document survives a Heroku dyno restart (local provider) or the S3 bucket (S3 provider).
7. Heroku logs and the CI job logs contain no secret, token or personal data.

Record the date, the result of each step and any fix as a comment on issue #69.

## Local container check

Before any Heroku deployment, check that the production image starts and that the health checks answer. With Docker Desktop and the local Supabase stack running, from the repository root:

    dotnet publish Phineas.Api --configuration Release --no-restore --output /tmp/phineas-api
    docker run --rm -p 8080:8080 -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Port=54322;Database=postgres;Username=postgres;Password=***" -e Clerk__Authority="https://<instance>.clerk.accounts.dev" -e Clerk__AuthorizedParties__0="http://localhost:5173" -e Cors__AllowedOrigins__0="http://localhost:5173" -e DocumentStorage__LocalRootPath="/tmp/documents" /tmp/phineas-api/Phineas.Api.dll

In another terminal, `http://localhost:8080/health/live` and `http://localhost:8080/health/ready` must both answer `Healthy`, and `http://localhost:8080/api/v1/auth/me` must answer 401. This validates the build, the configuration binding and the health checks; the Heroku and Cloudflare steps of the checklist still need an account.
