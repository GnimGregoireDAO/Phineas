## Context

La génération d'annonces par IA existe déjà :
- `IListingGenerator` / `ListingService` (Application)
- `HttpListingGenerator` (Infrastructure) — appelle un endpoint compatible OpenAI `chat/completions`
- endpoint `POST /api/v1/listings/generate` et écran frontend correspondant

Le provider actuel est un service HTTP externe (`ListingGenerator__BaseUrl`, `__Model`, `__ApiKey`) potentiellement payant. L'objectif est une solution **gratuite**, hébergée localement, avec **Ollama**.

## Goal

Remplacer ou rendre disponible un provider Ollama local gratuit pour la génération de brouillons d'annonces, sans dépendre d'un service payant.

## Implementation directions

- [ ] Ajouter un `OllamaListingGenerator` dans `Phineas.Infrastructure/Listings` implémentant `IListingGenerator` (endpoint `/api/generate` ou `/v1/chat/completions` d'Ollama).
- [ ] Étendre `ListingGeneratorOptions` avec un choix de provider (`Http` | `Ollama`) et un `BaseUrl` configurable via variable d'environnement (`ListingGenerator__Provider`, `ListingGenerator__BaseUrl`).
- [ ] Enregistrer le bon provider dans `ListingGeneratorRegistration` via `AddHttpClient` (rester compatible avec `HttpDescriptionTranslator` qui utilise déjà ces options).
- [ ] Documenter le lancement d'Ollama et le modèle recommandé dans `docs/` (modèle léger, exemple `llama3.2` ou équivalent).
- [ ] Ne jamais committer de clé ni d'URL d'un service payant ; le mode Ollama doit fonctionner sans `ApiKey`.

## Acceptance criteria

- [ ] Un brouillon d'annonce peut être généré avec Ollama local, sans service payant.
- [ ] Le provider par défaut en développement est Ollama (ou documentation claire pour le choisir).
- [ ] Les tests existants de `ListingService` et du endpoint `/generate` passent toujours.
- [ ] Aucun secret dans le code, la configuration commitée ou les logs.
