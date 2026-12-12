# API localization

## Language selection

The API reads the `Accept-Language` header and answers in French (`fr`, default), English (`en`) or Spanish (`es`). Regional variants fall back to their parent (`en-US` gives English). Any other language gives French.

## Error shape

Every handled error is a Problem Details object with:

- `status`: the HTTP status, identical in every language;
- `code`: a stable machine-readable code, identical in every language;
- `title` and `detail`: translated text for people;
- `errors`: field errors, only for `validation.failed`.

Clients must test `code` (or `status`), never `title` or `detail`.

Texts live in `Phineas.Api/Resources/ApiMessages.resx` (English), `ApiMessages.fr.resx` and `ApiMessages.es.resx`. A missing key falls back to the exception message. Field messages come from FluentValidation, which ships French, English and Spanish translations and follows the request culture.

Automatic 400 responses produced by data annotations before reaching the application layer, and 401/403 responses produced by the authentication middleware, are not translated.

## Error codes

| Code | Status | English title |
|---|---|---|
| `validation.failed` | 400 | Validation failed |
| `request.invalid` | 400 | Invalid request |
| `user.account_conflict` | 409 | Account conflict |
| `user.invalid_role` | 400 | Invalid role |
| `user.last_director` | 409 | Last Director |
| `user.not_found` | 404 | User not found |
| `vehicle.not_found` | 404 | Vehicle not found |
| `vehicle.duplicate_vin` | 409 | Vehicle conflict |
| `vehicle.has_dependencies` | 409 | Vehicle conflict |
| `vehicle.invalid_status_transition` | 409 | Invalid status transition |
| `vehicle.status_change_forbidden` | 403 | Status change forbidden |
| `vehicle.concurrency_conflict` | 409 | Vehicle conflict |
| `client.not_found` | 404 | Client not found |
| `client.duplicate_email` | 409 | Client conflict |
| `document.not_found` | 404 | Document not found |
| `document.parent_required` | 400 | Invalid request |
| `document.parent_not_found` | 404 | Parent not found |
| `document.unsupported` | 400 | Unsupported document |
| `document.too_large` | 413 | Document too large |
| `document.access_denied` | 403 | Access denied |
| `document.storage_unavailable` | 503 | Storage unavailable |
| `announcement.not_found` | 404 | Announcement not found |
| `announcement.vehicle_not_found` | 404 | Vehicle not found |
| `announcement.invalid_state` | 409 | Invalid announcement state |
| `listing.vehicle_not_found` | 404 | Vehicle not found |
| `listing.rate_limited` | 429 | Too many requests |
| `listing.invalid_response` | 502 | Invalid provider response |
| `listing.unavailable` | 503 | Listing generation unavailable |
| `data.conflict` | 409 | Data conflict |
| `messaging.conversation_not_found` | 404 | Conversation not found |
| `messaging.access_denied` | 403 | Messaging access denied |