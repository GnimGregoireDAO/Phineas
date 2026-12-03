# Changelog

All notable changes to this project are documented here. Releases follow
SemVer and are tagged from `main` as `vMAJOR.MINOR.PATCH`.

## [Unreleased]

### Added

- Automated production release pipeline: builds, lints, tests and security
  jobs gate the Heroku API deploy, Cloudflare Pages frontend deploy and the
  blocking smoke test (#70).
- Production release and rollback procedure in `docs/deployment/release.md`.

## [v0.1.0] - 2026-11-26

### Added

- Vehicle CRUD, search, status transitions, defects and location tracking.
- Client, announcement, transaction and document management.
- Localized interface (French, English, Spanish) and on-demand vehicle
  description translation with per-language cache.
- Production configuration: API on Heroku, frontend on Cloudflare Pages and
  managed PostgreSQL on Supabase (#69).

### Security

- Clerk JWT authentication and role-based authorization.
