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

The options are validated at startup (`ValidateOnStart`): an unknown provider or a relative root path stops the API from starting.

## Local development

Content is written to a temporary file and then moved into place, so a crash never leaves a partial document under a valid key. The root folder is outside the repository and the web root; no URL serves it directly. Documents are only returned through authenticated API endpoints (#58).

## Production

The production provider is not chosen yet (to confirm on #57). The candidate is Supabase Storage through its S3-compatible API, with a private bucket, credentials supplied only through environment secrets, and no public URLs. The adapter will implement the same `IDocumentStorage` contract and be selected with `DocumentStorage:Provider`.

## Failure ordering (used by #58)

1. Write the content with `SaveAsync`.
2. Save the document metadata.
3. If the metadata save fails, call `DeleteAsync` best-effort so no orphan content remains.