# Requirements — Phineas (Gestion des opérations en concession automobile)

> **Client :** Phineas — Représentant : Mehdi Zalai (mehdizalai@gmail.com)
> **Dernière mise à jour :** 2026-09-27

---

## Table des matières

- [1. Contexte et objectifs](#1-contexte-et-objectifs)
- [2. Portée du projet](#2-portée-du-projet)
- [3. Acteurs et rôles](#3-acteurs-et-rôles)
- [4. Exigences fonctionnelles](#4-exigences-fonctionnelles)
- [5. Règles métier (proposées)](#5-règles-métier-proposées)
- [6. Exigences non fonctionnelles](#6-exigences-non-fonctionnelles)
- [7. Contraintes techniques](#7-contraintes-techniques)
- [8. Sécurité et confidentialité](#8-sécurité-et-confidentialité)
- [9. Multilinguisme](#9-multilinguisme)
- [10. Priorisation (MoSCoW)](#10-priorisation-moscow)
- [11. Hypothèses et questions ouvertes pour le client](#11-hypothèses-et-questions-ouvertes-pour-le-client)
- [12. Références](#12-références)

---

## 1. Contexte et objectifs

Phineas est une concession automobile qui souhaite centraliser la gestion de ses opérations de vente et de financement (F&A) dans une application web unique. Actuellement, la recherche d'un véhicule physique ou d'un dossier client repose sur des processus manuels/dispersés, ce qui fait perdre du temps aux équipes et augmente le risque d'erreurs sur des données sensibles (dossiers financiers).

Objectifs principaux :

- Centraliser les opérations des départements des ventes et du financement (F&A)
- Réduire les pertes de temps liées à la recherche physique des véhicules ou des dossiers, notamment via un système de suivi par codes QR
- Garantir la sécurité et la confidentialité des données financières des clients (RBAC, piste d'audit, conformité Loi 25)
- Automatiser une partie de la création de contenu marketing (génération de description de véhicule assistée par IA)

---

## 2. Portée du projet

### 2.1 Dans le périmètre

- Gestion CRUD de l'inventaire de véhicules
- Suivi du cycle de vie d'un véhicule via code QR (génération, scan, changement de statut)
- Tableau de bord mis à jour en temps réel (SignalR) lors d'un changement de statut
- Gestion documentaire sécurisée (documents liés à un client et/ou un véhicule, contrôle d'accès par rôle, piste d'audit)
- Authentification et autorisation basées sur les rôles (ASP.NET Core Identity, puis Duende IdentityServer + JWT)
- Génération assistée par IA de descriptions de véhicules pour la vente, avec relecture obligatoire par l'utilisateur
- Exposition progressive de certaines fonctionnalités via une Web API documentée (Swagger/OpenAPI), consommée par des interfaces React
- Interface multilingue (FR/EN/ES)

### 2.2 Hors périmètre

- Place de marché publique multi-concessionnaires — l'application reste interne à une seule concession
- Intégration comptable ou de paie complète (facturation détaillée, comptabilité) — seul le suivi des transactions liées aux véhicules est visé
- Application mobile native — l'interface de scan QR est web responsive
- Intégration avec un DMS (Dealer Management System) tiers existant, sauf validation contraire avec l'enseignant

### 2.3 Extensions créatives proposées par l'équipe

_À compléter une fois les fonctionnalités de la section 4 livrées. Toute extension doit être présentée à l'enseignant/au client et documentée dans le backlog avant d'être développée._

Exemples de pistes possibles (à valider, non confirmées) :
- Notifications par courriel lors d'un changement de statut critique
- Export PDF d'une fiche véhicule
- Statistiques/tableau de bord analytique pour le directeur des ventes

---

## 3. Acteurs et rôles

| Rôle | Description | Accès / Droits principaux |
|---|---|---|
| Directeur des ventes / F&A | Gère l'équipe et supervise les opérations | Accès à l'ensemble des dossiers de financement, approbation des transactions, suivi de l'inventaire global |
| Conseiller aux ventes | Gère la relation client et les annonces | Création des profils clients, génération des annonces via l'IA, téléversement des documents de base, scan des QR |
| Mécanicien / Préparateur | Gère la préparation physique des véhicules | Scan des QR pour mise à jour de statut, accès limité aux fiches techniques |

**Remarque :** le cahier des charges ne mentionne pas de rôle "Administrateur système" distinct. À décider en équipe si un rôle technique séparé est nécessaire (ex. gestion des comptes utilisateurs), ou si cette responsabilité reste au Directeur.

---

## 4. Exigences fonctionnelles

> Le détail (acteurs, scénarios, préconditions/postconditions) est développé dans `use-cases.md`. Cette section liste les capacités attendues telles que décrites au client.

### 4.1 Gestion de l'inventaire et opérations CRUD
- Créer, consulter, modifier et supprimer les véhicules selon les droits de l'utilisateur
- Conserver les caractéristiques nécessaires au suivi et à la génération d'annonces (marque, modèle, année, kilométrage, etc.)
- Permettre la recherche et la consultation de l'inventaire

### 4.2 Suivi par codes QR
- Générer un code QR unique lors de l'ajout d'un véhicule
- Fournir une interface web/mobile permettant de scanner le code et d'identifier le véhicule
- Permettre à un utilisateur autorisé de modifier le statut (ex. *Inspection terminée*, *Nettoyage en cours*)

### 4.3 Temps réel (SignalR — obligatoire)
- Après un changement de statut, mettre à jour instantanément le tableau de bord des utilisateurs connectés
- Démontrer une véritable communication serveur-client en temps réel (pas de polling)

### 4.4 Gestion documentaire sécurisée
- Téléverser des documents avec validation des formats (PDF, images)
- Associer strictement les documents aux dossiers clients et/ou véhicules
- Restreindre l'accès aux documents financiers selon les rôles
- Prévoir une piste d'audit (qui a accédé à quel document, quand)

### 4.5 Sécurité et authentification
- ASP.NET Core Identity pour l'inscription/connexion
- Contrôle d'accès basé sur les rôles (RBAC)
- Authentification à deux facteurs (2FA)
- Protection renforcée des données et documents financiers

### 4.6 Générateur d'annonces IA
- Saisir les caractéristiques de base du véhicule (marque, modèle, année, kilométrage, autres infos pertinentes)
- Appeler une API d'IA pour générer une description destinée à la vente
- Permettre à l'utilisateur de relire et modifier le contenu généré avant utilisation

### 4.7 Web API, Swagger et React
- Exposer certaines fonctionnalités sous forme d'API REST documentée avec Swagger, après la version MVC/Razor et SignalR
- Faire évoluer certaines interfaces vers React (particulièrement recommandé pour le scan QR et les interfaces interactives)

### 4.8 Sécurité avancée
- Sécuriser l'architecture API/React avec Duende IdentityServer et JWT, après la mise en place d'ASP.NET Core Identity

### 4.9 Multilinguisme
- Application disponible au minimum en français (FR), anglais (EN) et espagnol (ES)
- Changement de langue facile pour l'utilisateur
- Localisation des libellés, menus, messages de validation et contenus principaux
- Utilisation des mécanismes natifs d'internationalisation/localisation d'ASP.NET Core

---

## 5. Règles métier (proposées)

Le client ne fournit pas de règles métier détaillées ; les règles ci-dessous sont **proposées par l'équipe** et doivent être validées avant implémentation.

| # | Règle proposée | Justification |
|---|---|---|
| RG-01 | Un véhicule possède un cycle de statuts défini (ex. `En inspection → Nettoyage → Disponible → Réservé → Vendu`) | Nécessaire pour que SignalR notifie des transitions cohérentes |
| RG-02 | Seul un Mécanicien/Préparateur ou un rôle supérieur peut modifier le statut d'un véhicule via scan QR | Cahier des charges, section 4.B |
| RG-03 | Un Mécanicien/Préparateur n'a pas accès aux dossiers financiers des clients | Cahier des charges, section 6 (RBAC) |
| RG-04 | Toute consultation d'un document financier doit être journalisée (utilisateur, date/heure, document) | Cahier des charges, section 4.D et 6 |
| RG-05 | Un document ne peut être téléversé que dans un format PDF ou image (jpg/png), avec une taille maximale à définir | Cahier des charges, section 4.D |
| RG-06 | Le contenu généré par l'IA ne peut pas être publié tel quel : une validation/édition humaine est obligatoire | Cahier des charges, section 4.F |

_À enrichir/ajuster pendant l'analyse et à faire valider par le client si un doute subsiste._

---

## 6. Exigences non fonctionnelles

| Catégorie | Exigence |
|---|---|
| Performance | Mise à jour du tableau de bord en temps quasi réel (< quelques secondes) après un changement de statut |
| Disponibilité | Application utilisable pendant les heures d'ouverture de la concession (pas d'exigence 24/7 formalisée par le client — à clarifier) |
| Utilisabilité | Interface responsive ; scan QR utilisable depuis un navigateur mobile sans application native |
| Maintenabilité | Respect des conventions du `CONTRIBUTING.md` ; couverture de tests ≥ 70 % (SonarQube) |
| Scalabilité | Non spécifiée par le client — hypothèse : usage interne à une seule concession, volumétrie modeste |
| Auditabilité | Piste d'audit obligatoire sur les accès aux documents sensibles |
| Conformité légale | Loi 25 du Québec sur les renseignements personnels |

---

## 7. Contraintes techniques

| Couche | Technologie imposée | Rôle |
|---|---|---|
| Backend (v1) | ASP.NET Core MVC + Razor | Première version du backend, interfaces dynamiques initiales |
| Persistance | Entity Framework Core + SQL Server | Persistance, relations, LINQ, migrations, CRUD |
| Authentification | ASP.NET Core Identity → Duende IdentityServer + JWT | Inscription, rôles, sécurité du compte, puis sécurisation avancée API/React |
| Temps réel | SignalR (obligatoire) | Communication serveur-client en temps réel |
| API | ASP.NET Core Web API + Swagger/OpenAPI | Endpoints REST documentés et testables |
| Frontend (évolution) | React | Interfaces évoluées, notamment scan QR et tableau de bord |
| IA | API d'IA externe (à choisir par l'équipe) | Génération de descriptions de véhicules |
| CI/CD | GitLab / Azure DevOps (option) | Gestion de versions, pipeline d'intégration/déploiement |

---

## 8. Sécurité et confidentialité

- Conformité visée avec la Loi 25 du Québec pour les renseignements personnels
- TLS/SSL pour les données en transit ; protection appropriée des documents sensibles au repos
- Minimisation des données collectées
- Piste d'audit pour les accès aux documents
- RBAC strict : un Mécanicien/Préparateur ne doit pas obtenir les mêmes accès qu'un Directeur des ventes/F&A
- 2FA activée au minimum pour les rôles ayant accès aux données financières 

---

## 9. Multilinguisme

- Langues minimales : Français (FR), Anglais (EN), Espagnol (ES)
- Mécanisme technique : internationalisation/localisation native d'ASP.NET Core (fichiers de ressources `.resx` ou équivalent)
- Éléments à localiser : libellés, menus, messages de validation, contenus principaux de l'interface
- Sélecteur de langue accessible facilement (ex. en-tête de l'application)

---

## 10. Priorisation (MoSCoW)

| Fonctionnalité | Priorité | Justification |
|---|---|---|
| CRUD Inventaire | Must | Fonctionnalité de base, socle du projet |
| Authentification / RBAC | Must | Exigence sécurité explicite du client |
| Suivi par QR | Must | Fonctionnalité phare demandée explicitement |
| Temps réel (SignalR) | Must | Techno obligatoire du cours et du client |
| Gestion documentaire sécurisée | Must | Exigence sécurité/confidentialité explicite |
| Multilinguisme FR/EN/ES | Must | Exigence explicite section 4.I |
| Générateur d'annonces IA | Should | Fonctionnalité différenciante mais non bloquante pour le MVP |
| Web API + Swagger | Should | Étape planifiée après MVC/Razor (Phase 6) |
| Migration vers React | Should | Étape planifiée après l'API (Phase 7) |
| Duende IdentityServer + JWT | Should | Sécurité avancée, planifiée en fin de parcours (Phase 8) |
| 2FA | Should | Mentionnée "selon progression" dans le cahier des charges |
| CI/CD | Could | Présenté comme optionnel dans le cahier des charges |
| Extensions créatives | Won't (pour l'instant) | À proposer seulement après livraison des fonctionnalités "Must"/"Should" |

---

## 11. Hypothèses et questions ouvertes pour le client

| # | Question | Statut | Réponse du client |
|---|---|---|---|
| Q1 | Quels statuts précis doit suivre un véhicule ? | En attente | |
| Q4 | La langue par defaud du site est elle prédéfini ou est ce qu'elle dépend de la langue du navigateur de l'utilisateur ? | En attente | |
| Q5 | Quel est le périmètre de l'audit ? | En attente | |



---

## 12. Références

- Cahier des charges — Phineas, Applications Web 3 (420-G63-RO), fourni par l'enseignant D. Ahamada
- [`use-cases.md`](./use-cases.md)
- [`data-model.md`](../database/data-model.md)
- [`architecture-backend.md`](../../backend/docs/architecture-backend.md)
- [`wireframes/`](../design/wireframes/)