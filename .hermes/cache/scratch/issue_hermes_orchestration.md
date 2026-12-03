## Context

L'issue #83 ajoute un provider Ollama local gratuit pour la génération d'annonces. Le souhait est d'aller plus loin : placer **Hermes** (l'agent) comme orchestrateur au-dessus du modèle local, toujours sans coût de service payant.

## Goal

Étudier puis intégrer une couche d'orchestration légère où Hermes reçoit la demande de génération, prépare le contexte (données du véhicule, ton, langue), appelle le modèle local Ollama, et renvoie un brouillon validé — sans dépendre d'une API payante.

## Points à cadrer avant implémentation

- [ ] Confirmer comment Hermes est exposé (CLI local ? endpoint ?) et comment l'API .NET peut l'appeler sans secret.
- [ ] Vérifier que l'orchestration reste dans l'infrastructure (aucune dépendance à Hermes dans `Application` ou `Domain`).
- [ ] Définir le contrat : `IListingGenerator` reste l'interface, une implémentation `HermesListingGenerator` est ajoutée.
- [ ] Décider si Hermes remplace ou complète `OllamaListingGenerator` (#83).
- [ ] Documenter l'installation locale (Ollama + Hermes) dans `docs/`.

## Acceptance criteria

- [ ] Un brouillon d'annonce est généré via Hermes + Ollama localement, sans service payant.
- [ ] `Application` et `Domain` ne dépendent ni de Hermes ni d'Ollama.
- [ ] Aucun secret ou token dans le code, la configuration commitée ou les logs.
- [ ] Les tests de `ListingService` et du endpoint `/generate` passent toujours.

## Depends on

#83 (provider Ollama local).
