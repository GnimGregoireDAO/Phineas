# Production release and rollback

## Scope

This document covers the release of the production topology selected in #69:
API on Heroku (`frozen-meadow-32305`), frontend on Cloudflare Pages
(`phineas-83e.pages.dev`), PostgreSQL on Supabase. The pipeline definition is
`.gitlab-ci.yml`; this document is the human procedure around it.

## Versioning

Releases use SemVer tags `vMAJOR.MINOR.PATCH`, created from `main` only:

    git checkout main && git pull --ff-only
    git tag -a v1.2.0 -m "Release v1.2.0"
    git push origin v1.2.0

Pushing the tag triggers `deploy_api`, `deploy_frontend` and `smoke_test`
automatically. The same three jobs can be triggered manually from the
pipeline of `main` for a rehearsal; in that case `allow_failure: true` on the
deploy jobs lets the pipeline stay green — always open the job trace and
require a successful push line before declaring success.

## Owners

| Role | Responsibility |
|---|---|
| Maintainer (approver) | Reviews the MR, approves the release tag, is on call during the deploy |
| CI/CD | Gates every deploy behind build, lint, test and security jobs |
| Smoke test | Blocks the release automatically when health, contract or frontend fail |

## Sequence

1. **Changelog**: add the release entry (version, date, notable changes) to `CHANGELOG.md` on `main`.
2. **Database backup**: take a Supabase backup before any migration. The command is provider-specific; record the exact command you used in the release notes so it can be repeated.
3. **Migrations first**: apply pending EF Core migrations with `dotnet ef database update` following `docs/deployment/migrations.md`. Migrations must be backwards compatible with the version currently deployed.
4. **Tag**: create and push the `vX.Y.Z` tag from `main`.
5. **Pipeline**: wait for build, lint, test and security jobs to pass; the deploy jobs then run automatically on the tag.
6. **Smoke test**: `smoke_test` checks `/health/ready` (must answer `Healthy`), `GET /api/v1/auth/me` without a token (must answer 401 Problem Details) and the frontend URL (must answer 200). A failure fails the release.
7. **Verify**: confirm the Heroku release and the Cloudflare deployment correspond to the tag's commit.

Secrets come exclusively from protected, masked CI/CD variables. Deploy jobs
run `set +x` and never echo a variable value. Review logs and artifacts for
tokens before closing the release.

## Rollback

### API

Heroku keeps the release history:

    heroku releases --app frozen-meadow-32305
    heroku rollback v<previous-release> --app frozen-meadow-32305

`heroku rollback` swaps the slug back to the previous release. It does **not**
roll back the database.

### Frontend

Cloudflare Pages keeps every deployment. In the Cloudflare dashboard:
**Pages → phineas-83e → Deployments → Rollback** on the previous successful
deployment. Alternatively, redeploy the previous tag's commit with wrangler. The
Cloudflare project name is read from the protected CI variable
`CLOUDFLARE_PAGES_PROJECT` — confirm it matches the production project before
the first tagged release (`phineas-83e` is the deployment subdomain, not
necessarily the project name).

### Database

EF Core migrations are not reversed in production. A faulty migration is
handled either by a new forward migration (preferred) or by restoring the
backup taken in step 2. Never edit an applied migration.

## Rehearsal

A rollback must be rehearsed in a non-production environment at least once
per sprint. Record the date, exact steps, duration and outcome as a comment on
#70. A rehearsal is not complete until the smoke checks pass against the
rolled-back environment.
