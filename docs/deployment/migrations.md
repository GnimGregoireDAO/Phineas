# Database migrations in production

## Rule

The API applies migrations automatically **only in Development**. In staging and production, migrations are a separate, explicit step run by a maintainer (or a protected CI job), never at application start-up.

## Order

1. Back up the database (see the provider backup command in `production.md`).
2. Apply the migrations.
3. Deploy the new API version.

Migrations must stay backwards compatible with the API version currently running (add columns and tables first, remove them in a later release), because steps 2 and 3 are not atomic.

## Command

Run from the repository root, with the production connection string supplied on the command line only (never saved in a file or committed):

    dotnet ef database update --project backend/Phineas.Infrastructure --startup-project backend/Phineas.Api --connection "<production connection string>"

To review the SQL before applying it:

    dotnet ef migrations script --idempotent --project backend/Phineas.Infrastructure --startup-project backend/Phineas.Api --output migration.sql

Delete `migration.sql` after review; it can reveal the schema.

## Rollback

EF Core migrations are not rolled back in production. A faulty migration is fixed with a new forward migration, or by restoring the backup taken in step 1.