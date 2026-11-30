# Vehicle description translation (#63, #41)

The Director writes a vehicle description in a single language. Every user reads it in the interface language (fr, en or es).

## Flow

1. The vehicle screen calls `GET /api/v1/vehicles/{id}/description?language=en` (any role). Without `language`, the request culture (`Accept-Language`) is used; an unsupported language falls back to French.
2. The API looks for a cached translation in `vehicle_description_translations` (one row per vehicle and language). The row stores the SHA-256 of the source text, so editing the description invalidates the cache automatically.
3. On a cache miss, the text is translated by the AI provider already configured for listings (`ListingGenerator`, OpenAI-compatible), then cached. One provider call per text and per language.
4. When the provider is disabled (default) or fails, the original text is returned with `status: Unavailable`; the screen shows it with a short notice. A translation failure never breaks the vehicle screen.

## Privacy (Law 25)

Only the description text is sent to the provider: no VIN, QR code, client or user data. Logs contain the vehicle id only, never the text. The system prompt tells the model to treat the text as content, not instructions.

## Response

| Field | Meaning |
|---|---|
| `text` | Text to display, or `null` when the vehicle has no description |
| `language` | Language actually served |
| `status` | `Translated`, `Unavailable` (original shown) or `Original` (no description) |