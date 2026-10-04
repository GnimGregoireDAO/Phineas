# Project Overview

## 1. Context

- **Methodology:** Agile (Scrum-inspired, 2-week sprints, regular client check-ins)
- **Client:** Phineas — represented by Mehdi Zalai (mehdizalai@gmail.com)

## 2. Problem Statement

Car dealerships (concessions automobiles) manage sales and financing (F&A) operations through fragmented, manual processes: vehicles are located physically on the lot, financial documents are handled without strict access control, and marketing listings are written by hand. This leads to wasted time, inconsistent data, and risk to sensitive financial/personal data. Phineas needs a centralized internal application to manage vehicle inventory, track vehicle status in real time, securely handle client/financial documents, and automate marketing content generation — while enforcing role-based access and privacy compliance (Québec's Law 25).

## 3. Objectives

- Centralize sales and financing (F&A) department operations in one application
- Reduce time lost searching for vehicles or physical/digital files
- Guarantee security and confidentiality of clients' financial data
- Automate marketing content creation for vehicle listings

## 4. Target Users

| Persona | Needs | Goals |
|---|---|---|
| Sales/F&A Director | Full visibility on inventory and financing files, team management | Approve transactions, oversee global inventory, manage team |
| Sales Advisor | Fast access to client profiles, document upload, QR scanning | Create client profiles, generate AI listings, locate vehicles via QR |
| Mechanic / Preparer | Access to technical sheets only, status updates | Update vehicle status via QR scan (e.g. inspection done, cleaning in progress) |


## 5. Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Web API |
| Database | Postgre SQL + Entity Framework Core |
| Frontend | React (evolved interfaces, notably QR scan & dashboard) |
| Authentication | ASP.NET Core Identity → Duende IdentityServer + JWT (advanced phase) |
| Real-time | SignalR |
| API Documentation | Swagger / OpenAPI |
| AI Integration | External AI API (vehicle listing generation) |
| Localization | ASP.NET Core i18n/l10n (FR/EN/ES) |
| CI/CD | GitLab CI (or Azure DevOps) |

## 6. Architecture Summary

The application is built as a decoupled architecture from the start: a React single-page application serves as the sole frontend, consuming a documented ASP.NET Core Web API (REST, Swagger/OpenAPI) as the backend. EF Core handles persistence against Postgre SQL, with ASP.NET Core Identity managing authentication and role-based access control (RBAC). SignalR provides real-time updates — pushed from the API to connected React clients — so the dashboard reflects vehicle status changes instantly. All interfaces, including the QR scanning experience and dashboards, are built in React and communicate exclusively through the API. In a later phase, the API/React layer is further secured with Duende IdentityServer and JWT. The architecture evolves progressively feature by feature, sprint by sprint, but the overall shape — React frontend + ASP.NET Core Web API backend — stays consistent throughout the project.

> Full architecture diagram: [link to docs/architecture.md or diagram file]

## 7. Core Features

1. Vehicle inventory management (CRUD, search, consultation)
2. QR code generation & scan-based status tracking
3. Real-time dashboard updates (SignalR)
4. Secure document management with audit trail
5. Role-based authentication & security (Identity, RBAC, 2FA)
6. AI-powered marketing listing generator
7. REST API (Swagger) + React interfaces
8. Advanced API security (Duende IdentityServer + JWT)
9. Multilingual interface (FR/EN/ES)

## 10. Project Timeline

| Sprint | Weeks | Goal |
|---|---|---|
| Sprint 1 | Week 1 | Analysis & design: actors, use cases, data model, vehicle/QR cycle, security, architecture, wireframes, initial backlog |
| Sprint 1 | Weeks 2-3 | vehicle inventory CRUD (EF Core/Postgre SQL), FR/EN/ES localization setup |
| Sprint 2 | Weeks 4-5 | ASP.NET Core Identity, roles (Director/Advisor/Mechanic), RBAC, 2FA |
| Sprint 3 | Weeks 6-7 | Business features: QR tracking, status workflow, search, documents, audit trail |
| Sprint 4 | Weeks 8-9 | SignalR real-time dashboard; start Web API + Swagger |
| Sprint 5 | Weeks 10-11 | React interfaces (QR scan, dashboard); Duende IdentityServer + JWT |
| Sprint 6 | Weeks 12-13 | AI listing generator, tests, CI/CD, documentation, final delivery & demo |

## 11. Related Documents

- [CONTRIBUTING.md](/CONTRIBUTING.md) — conventions & workflow
- [README.md](/README.md) — setup & run instructions
- [Architecture](./docs/architecture.md)
- [Database Schema](./docs/database-schema.md)

---

*This document gives a high-level understanding of the project. For setup instructions, see README.md.*