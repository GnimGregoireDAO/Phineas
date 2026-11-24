# Production configuration

## Topology

| Part | Host | Notes |
|---|---|---|
| Frontend (React/Vite) | Cloudflare Pages | Static build, `https://<frontend-host>` |
| API (ASP.NET Core) | Fly.io, app `phineas-api`, region `yul` | Docker image, internal port 8080, HTTPS forced |
| Database | Managed PostgreSQL | Distinct database per environment |
| Documents | Supabase Storage private bucket through its S3 API (`DocumentStorage__Provider=S3`); the Fly volume `phineas_documents` remains the fallback while `Provider=Local` | Provider decided in #57 |
| Authentication | Clerk production instance | Distinct from the development instance |

## Environments

| Environment | API | Database | Clerk |
|---|---|---|---|
| Development | `dotnet run`, local Supabase | Local Postgres (port 54322) | Development instance |
| Staging (optional) | Fly app `phineas-api-staging` | Staging database | Development instance |
| Production | Fly app `phineas-api` | Production database | Production instance |

## Variables

| Name | Where it is stored | Secret |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | Fly secret | Yes |
| `Clerk__Authority` | Fly secret | No |
| `Clerk__AuthorizedParties__0` | Fly secret | No |
| `Cors__AllowedOrigins__0` | Fly secret (`https://<frontend-host>`) | No |
| `Bootstrap__DirectorEmails__0` | Fly secret | Yes (personal data) |
| `ListingGenerator__Enabled` | Fly secret | No |
| `ListingGenerator__BaseUrl` | Fly secret | No |
| `ListingGenerator__Model` | Fly secret | No |
| `ListingGenerator__ApiKey` | Fly secret | Yes |
| `DocumentStorage__Provider`, `DocumentStorage__LocalRootPath` | `backend/fly.toml` (override `Provider` with a Fly secret to switch to `S3`) | No |
| `DocumentStorage__S3__ServiceUrl`, `DocumentStorage__S3__Region`, `DocumentStorage__S3__Bucket` | Fly secret | No |
| `DocumentStorage__S3__AccessKeyId`, `DocumentStorage__S3__SecretAccessKey` | Fly secret | Yes |
| `FLY_API_TOKEN` | GitLab CI/CD variable, protected and masked | Yes |
| `CLOUDFLARE_API_TOKEN` | GitLab CI/CD variable, protected and masked | Yes |
| `VITE_CLERK_PUBLISHABLE_KEY` | Cloudflare Pages build variable | No (public key) |
| `VITE_API_BASE_URL` | Cloudflare Pages build variable (`https://<api-host>/api/v1`) | No |

The frontend only receives the two `VITE_*` values. No secret is ever placed in a `VITE_*` variable, in `appsettings*.json` or in git.

Setting the API secrets (values between angle brackets are placeholders):

    fly secrets set --app phineas-api ConnectionStrings__DefaultConnection="<connection string>" Clerk__Authority="https://<clerk-production-domain>" Clerk__AuthorizedParties__0="https://<frontend-host>" Cors__AllowedOrigins__0="https://<frontend-host>" Bootstrap__DirectorEmails__0="<first director e-mail>"

The document volume is created once:

    fly volumes create phineas_documents --app phineas-api --region yul --size 1

## Health checks

| Path | Meaning | Authentication |
|---|---|---|
| `/health/live` | The process answers (no dependency checked) | Anonymous |
| `/health/ready` | The process answers and PostgreSQL is reachable | Anonymous |

Both are declared as Fly checks in `backend/fly.toml`. They return only `Healthy`, `Degraded` or `Unhealthy`, never details.

## Clerk

- Production instance issuer: copy it into `Clerk__Authority`.
- Authorized parties and allowed origins: only `https://<frontend-host>`.
- The publishable key of the production instance goes into `VITE_CLERK_PUBLISHABLE_KEY` on Cloudflare Pages.

## CORS and DNS

- `Cors__AllowedOrigins__0` lists the exact frontend origin, with no wildcard.
- The API host is the Fly hostname or a custom domain pointed to Fly with `fly certs add <api-host>`.
- The frontend host is the Cloudflare Pages domain or a custom domain configured in Cloudflare.

## Validation checklist (non-production first)

1. `fly deploy --app phineas-api-staging --config backend/fly.toml` succeeds when run from the **repository root** (the Docker build context is the root, as in the `docker_backend` CI job).
2. `https://<api-host>/health/live` and `/health/ready` return 200.
3. `GET https://<api-host>/api/v1/auth/me` without a token returns 401 Problem Details.
4. Signing in from the Cloudflare preview reaches the dashboard (CORS and Clerk accepted).
5. A request from another origin is refused by CORS.
6. Uploading then downloading a document survives a `fly machine restart` (volume mounted).
7. `fly logs` and the CI job logs contain no secret, token or personal data.

Record the date, the result of each step and any fix as a comment on issue #69.

## Local container check

Before any Fly deployment, check that the production image starts and that the health checks answer. With Docker Desktop and the local Supabase stack running, from the repository root:

    docker build --file backend/Phineas.Api/Dockerfile --tag phineas-api:local .
    docker run --rm -p 8080:8080 -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Port=54322;Database=postgres;Username=postgres;Password=postgres" -e Clerk__Authority="https://<instance>.clerk.accounts.dev" -e Clerk__AuthorizedParties__0="http://localhost:5173" -e Cors__AllowedOrigins__0="http://localhost:5173" -e DocumentStorage__LocalRootPath="/tmp/documents" phineas-api:local

In another terminal, `http://localhost:8080/health/live` and `http://localhost:8080/health/ready` must both answer `Healthy`, and `http://localhost:8080/api/v1/auth/me` must answer 401. This validates the image, the configuration binding and the health checks; the Fly and Cloudflare steps of the checklist still need an account.
