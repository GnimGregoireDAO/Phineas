# Local AI with Ollama

The AI listing draft feature is free to run locally. Ollama serves a model on
your machine; no API key and no paid service are required.

## Install and start Ollama

```bash
# macOS / Windows: install from https://ollama.com/download
# Linux:
curl -fsSL https://ollama.com/install.sh | sh

# Start the server and pull the recommended model.
# qwen2.5:7b is preferred: it follows structured JSON reliably and fits in 8 GB RAM.
ollama serve
ollama pull qwen2.5:7b
```

Verify the server answers:

```bash
curl http://localhost:11434/api/tags
```

## Configure the API

In `Phineas.Api/appsettings.Development.json` (never commit a real secret):

```json
"ListingGenerator": {
  "Provider": "Ollama",
  "Enabled": true,
  "BaseUrl": "http://localhost:11434",
  "Model": "qwen2.5:7b",
  "TimeoutSeconds": 60
}
```

`ApiKey` is intentionally absent: Ollama does not authenticate. When
`Provider` is `Ollama`:

- `IListingGenerator` is bound to `OllamaListingGenerator`, which posts to
  `/api/generate` with `stream: false` and `format: "json"`.
- `IDescriptionTranslator` keeps using the OpenAI-compatible endpoint, served
  by Ollama under `/v1/chat/completions`. No `Authorization` header is sent.

When `Provider` is `Http` (the default), the previous OpenAI-compatible
provider is used and `ApiKey` is required.

## Verify

Call the existing endpoint and confirm a draft comes back (auth required):

```http
POST /api/v1/listings/generate
Content-Type: application/json

{ "vehicleId": "...", "tone": "neutral", "language": "fr" }
```

The draft is always a proposal: no listing is saved until a staff member
reviews it.

## Troubleshooting

| Symptom | Cause |
|---|---|
| `ListingProviderUnavailableException` | Ollama not running or `BaseUrl` wrong |
| Invalid response error | Model too small for JSON mode — use `qwen2.5:7b` |
| Timeout on first request | Model download still in progress; raise `TimeoutSeconds` |

## Why no Hermes orchestration (issue #84)

Hermes was evaluated as an orchestrator above Ollama for this task. It was
dropped after real tests on the VPS: its thick system prompt destabilises small
local models, which then invent facts or ignore the JSON-only instruction; the
64K-context variant needed by Hermes also timed out on CPU. Hermes remains
installed and useful for other work, but listing generation is a pure
structured-data transform: `OllamaListingGenerator` with Ollama's `format: json`
constraint produces valid JSON deterministically, without an agent layer.
