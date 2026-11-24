# AI listing generation

## Flow

`POST /api/v1/listings/generate` (Director, Sales Advisor) loads the vehicle, builds a `ListingPrompt`, calls `IListingGenerator` and returns a **draft**. Nothing is saved, published or changed on the vehicle: staff must review and edit the text, then save it as an announcement (#74, #66).

## Data sent to the provider

Only: make, model, year, mileage, color, the staff description of the vehicle, the language and the optional tone. The VIN, the QR code, client data, user data and prices are never sent. `ListingPrompt` has no field for them, and a test checks it.

## Provider

`HttpListingGenerator` calls any OpenAI-compatible `POST {BaseUrl}/chat/completions` endpoint (OpenAI, Mistral, Groq, a local Ollama server). The provider is to confirm with the client; changing it is a configuration change only.

## Configuration (`ListingGenerator` section)

| Key | Default | Secret |
|---|---|---|
| `Enabled` | `false` | No |
| `BaseUrl` | empty (e.g. `https://api.openai.com/v1`, `http://localhost:11434/v1`) | No |
| `Model` | empty (model name offered by the provider) | No |
| `ApiKey` | empty | **Yes**: user-secrets or environment variable only |
| `TimeoutSeconds` | `30` | No |

When `Enabled` is true, `BaseUrl`, `Model` and `ApiKey` are required (validated at startup). Local setup:

    dotnet user-secrets init --project backend/Phineas.Api
    dotnet user-secrets set "ListingGenerator:Enabled" "true" --project backend/Phineas.Api
    dotnet user-secrets set "ListingGenerator:BaseUrl" "https://api.openai.com/v1" --project backend/Phineas.Api
    dotnet user-secrets set "ListingGenerator:Model" "<model name>" --project backend/Phineas.Api
    dotnet user-secrets set "ListingGenerator:ApiKey" "<key>" --project backend/Phineas.Api

Production uses the environment variables `ListingGenerator__Enabled`, `ListingGenerator__BaseUrl`, `ListingGenerator__Model` and `ListingGenerator__ApiKey` (secret).

## Errors

| Situation | Status |
|---|---|
| Generation disabled, provider down, timeout | 503 |
| Provider rate limit (`Retry-After` forwarded) | 429 |
| Too many requests from one user (5 per minute) | 429 |
| Unusable provider answer | 502 |
| Unknown vehicle | 404 |
| Invalid language or tone | 400 |

In every error case the user keeps the possibility to write the listing manually.