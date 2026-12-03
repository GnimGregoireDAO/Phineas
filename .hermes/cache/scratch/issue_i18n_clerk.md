## Problem

L'internationalisation de l'interface est en place (français par défaut, anglais et espagnol), mais sur les écrans **login et signup**, le widget Clerk rend mal : certains `span` sont coupés et les bordures sont mal découpées. Le défaut a été observé visuellement ; il faut le reproduire dans les trois langues et le corriger.

## Où regarder

- `frontend/src/features/auth/LoginPage.tsx`, `SignupPage.tsx` — composants `<SignIn>` / `<SignUp>`
- `frontend/src/features/auth/clerkAppearance.ts` — classes appliquées aux éléments Clerk
- `frontend/src/App.css` (lignes ~320-400) — styles `.clerk-*`

Le style `.clerk-card { padding: 0 !important; border: 0 !important; }` et les `min-height`/`border-radius` forcés sur les champs sont les candidats les plus probables.

## Acceptance criteria

- [ ] Reproduire le défaut sur `/login` et `/signup` en `fr`, `en`, `es` (captures d'écran jointes à l'issue).
- [ ] Corriger le rendu des `span` et des bordures sans `!important` supplémentaire inutile.
- [ ] Les trois langues affichent un formulaire lisible, sans texte tronqué ni bordure cassée.
- [ ] Les tests frontend passent et une capture par langue est ajoutée à la MR.

## Notes

Aucun secret ni donnée personnelle dans les captures (utiliser un compte de test).
