# Document storage

## Contract

`Phineas.Application.Documents.Interfaces.IDocumentStorage` is the only way the application reads or writes document content:

- `SaveAsync(content, contentType)` stores the bytes and returns an opaque key (32 lower-case hex characters). The user's file name is never used on disk.
- `OpenReadAsync(key)` returns a stream the caller must dispose (`await using`).
- `DeleteAsync(key)` is idempotent: deleting missing content succeeds.

Provider failures surface as `DocumentStorageException`. Its message never contains a path, a key prefix or a secret. Invalid keys are rejected with `ArgumentException`, which also blocks path traversal.

## Configuration (`DocumentStorage` section)

| Key | Default | Secret |
|---|---|---|
| `Provider` | `Local` | No |
| `LocalRootPath` | `%LOCALAPPDATA%\Phineas\documents` when empty | No |
| `MaxFileSizeBytes` | `10485760` (10 MB) | No |
| `AllowedContentTypes` | `application/pdf`, `image/jpeg`, `image/png` | No |
| `S3:ServiceUrl` | empty (required when `Provider` is `S3`) | No |
| `S3:Region` | `us-east-1` | No |
| `S3:Bucket` | empty (required when `Provider` is `S3`) | No |
| `S3:AccessKeyId` | empty (required when `Provider` is `S3`) | **Yes** |
| `S3:SecretAccessKey` | empty (required when `Provider` is `S3`) | **Yes** |

The options are validated at startup (`ValidateOnStart`): an unknown provider or a relative root path stops the API from starting.

## Local development

Content is written to a temporary file and then moved into place, so a crash never leaves a partial document under a valid key. The root folder is outside the repository and the web root; no URL serves it directly. Documents are only returned through authenticated API endpoints (#58).

## Production

Decision (#57): Supabase Storage, already part of the stack, through its S3-compatible API, implemented by `S3CompatibleDocumentStorage` with the AWS SDK (path-style addressing, checksums only when required). The same adapter works with AWS S3, Cloudflare R2 or MinIO.

- The bucket is **private**: no public URL exists, content is only served by `GET /api/v1/documents/{id}/content` after the permission check and the audit entry.
- Object keys are the same opaque 32-character keys as the local adapter.
- `AccessKeyId` and `SecretAccessKey` come only from secrets (Fly secrets, user-secrets), never from `appsettings*.json` or git.
- Switching provider is configuration only: `DocumentStorage__Provider=S3` plus the `DocumentStorage__S3__*` variables. `Local` stays the default for development and tests.

Local trial against the Supabase CLI stack: in Studio (http://localhost:54323) create a **private** bucket named `documents`, read the S3 access keys with `npx supabase status`, then:

    dotnet user-secrets set "DocumentStorage:Provider" "S3" --project backend/Phineas.Api
    dotnet user-secrets set "DocumentStorage:S3:ServiceUrl" "http://127.0.0.1:54321/storage/v1/s3" --project backend/Phineas.Api
    dotnet user-secrets set "DocumentStorage:S3:Region" "local" --project backend/Phineas.Api
    dotnet user-secrets set "DocumentStorage:S3:Bucket" "documents" --project backend/Phineas.Api
    dotnet user-secrets set "DocumentStorage:S3:AccessKeyId" "<access key>" --project backend/Phineas.Api
    dotnet user-secrets set "DocumentStorage:S3:SecretAccessKey" "<secret key>" --project backend/Phineas.Api

Remove these secrets (`dotnet user-secrets clear --project backend/Phineas.Api`) to go back to the local folder.

## Failure ordering (used by #58)

1. Write the content with `SaveAsync`.
2. Save the document metadata.
3. If the metadata save fails, call `DeleteAsync` best-effort so no orphan content remains.