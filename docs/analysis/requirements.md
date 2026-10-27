# Requirements — Phineas (Dealership Operations Management)

> **Client:** Phineas — Representative: Mehdi Zalai (mehdizalai@gmail.com)
> **Last updated:** 2026-09-27

---

## Table of Contents

- [1. Context and Objectives](#1-context-and-objectives)
- [2. Project Scope](#2-project-scope)
- [3. Actors and Roles](#3-actors-and-roles)
- [4. Functional Requirements](#4-functional-requirements)
- [5. Business Rules (Proposed)](#5-business-rules-proposed)
- [6. Non-Functional Requirements](#6-non-functional-requirements)
- [7. Technical Constraints](#7-technical-constraints)
- [8. Security and Confidentiality](#8-security-and-confidentiality)
- [9. Multilingual Support](#9-multilingual-support)
- [10. Prioritization (MoSCoW)](#10-prioritization-moscow)
- [11. Assumptions and Open Questions for the Client](#11-assumptions-and-open-questions-for-the-client)
- [12. References](#12-references)

---

## 1. Context and Objectives

Phineas is a car dealership that wants to centralize its sales and financing (F&A) operations into a single web application. Currently, locating a physical vehicle or a client file relies on manual, scattered processes, which wastes staff time and increases the risk of errors on sensitive data (financing files).

Main objectives:

- Centralize operations across the sales and financing (F&A) departments
- Reduce time lost searching for vehicles or physical files, notably through a QR code tracking system
- Guarantee the security and confidentiality of clients' financial data (RBAC, audit trail, Law 25 compliance)
- Automate part of the marketing content creation process (AI-assisted vehicle description generation)

---

## 2. Project Scope

### 2.1 In Scope

- CRUD management of vehicle inventory
- Tracking a vehicle's lifecycle via QR code (generation, scan, status change)
- Real-time dashboard updates (SignalR) upon a status change
- Secure document management (documents linked to a client and/or vehicle, role-based access control, audit trail)
- Authentication through Clerk and role-based authorization using local application roles
- Public Clerk self-sign-up during initial onboarding; new accounts receive no privileged application role automatically
- AI-assisted generation of vehicle descriptions for sale, with mandatory user review
- Progressive exposure of certain features via a documented Web API (Swagger/OpenAPI), consumed by React interfaces
- Multilingual interface (FR/EN/ES)

### 2.2 Out of Scope

- Public multi-dealer marketplace — the application remains internal to a single dealership
- Full accounting or payroll integration (detailed invoicing, accounting) — only vehicle-related transaction tracking is targeted
- Native mobile application — the QR scan interface is web-responsive
- Integration with a third-party DMS (Dealer Management System), unless otherwise approved by the instructor

### 2.3 Creative Extensions Proposed by the Team

_To be completed once the features in Section 4 are delivered. Any extension must be presented to the instructor/client and documented in the backlog before being developed._

Possible directions (to be validated, not confirmed):
- Email notifications on a critical status change
- PDF export of a vehicle sheet
- Analytics dashboard for the sales director
- Add video files for car report

---

## 3. Actors and Roles

| Role | Description | Main Access / Rights |
|---|---|---|
| Sales / F&A Director | Manages the team and oversees operations | Access to all financing files, transaction approval, oversight of global inventory |
| Sales Advisor | Manages client relationships and listings | Creates client profiles, generates AI listings, uploads base documents, scans QR codes |
| Mechanic / Preparer | Handles physical vehicle preparation | Scans QR codes to update status, limited access to technical sheets |

**Note:** The client brief does not mention a separate "System Administrator" role. To be decided by the team whether a dedicated technical role is needed (e.g. user account management), or whether this responsibility stays with the Director.

---

## 4. Functional Requirements

> Details (actors, scenarios, pre/postconditions) are developed in `use-cases.md`. This section lists the capabilities expected as described by the client.

### 4.1 Inventory Management and CRUD Operations
- Create, view, edit, and delete vehicles according to user permissions
- Retain the characteristics needed for tracking and listing generation (make, model, year, mileage, etc.)
- Allow searching and browsing the inventory

### 4.2 QR Code Tracking
- Generate a unique QR code when a vehicle is added
- Provide a web/mobile interface to scan the code and identify the vehicle
- Allow an authorized user to update the status (e.g. *Inspection completed*, *Cleaning in progress*)

### 4.3 Real-Time Updates (SignalR — mandatory)
- After a status change, instantly update the dashboard for connected users
- Demonstrate genuine server-client real-time communication (no polling)

### 4.4 Secure Document Management
- Upload documents with format validation (PDF, images)
- Strictly associate documents with client and/or vehicle files
- Restrict access to financial documents based on roles
- Maintain an audit trail (who accessed which document, when)

### 4.5 Security and Authentication
- Clerk for sign-in, public sign-up during initial onboarding, credential storage, and sessions
- Synchronize the authenticated Clerk identity to a local application profile
- Role-based access control (RBAC)
- Two-factor authentication (2FA) through the configured identity provider
- Enhanced protection for financial data and documents

### 4.6 AI Listing Generator
- Enter the vehicle's basic characteristics (make, model, year, mileage, other relevant info)
- Call an AI API to generate a sales-oriented description
- Allow the user to review and edit the generated content before use

### 4.7 Web API, Swagger, and React
- Expose certain features as a documented REST API with Swagger, after the MVC/Razor and SignalR version
- Evolve certain interfaces toward React (particularly recommended for QR scanning and interactive interfaces)

### 4.8 Authentication and API Security
- Clerk owns sign-in, sign-up, credentials, and sessions.
- The API validates Clerk session JWTs and synchronizes the authenticated profile to PostgreSQL.
- The API does not accept passwords or caller-selected identity/roles for profile synchronization.
- Public self-sign-up is enabled for initial onboarding; role assignment is a separate administrative operation.

### 4.9 Multilingual Support
- Application available at minimum in French (FR), English (EN), and Spanish (ES)
- Easy language switching for the user
- Localization of labels, menus, validation messages, and main content
- Use of ASP.NET Core's native internationalization/localization mechanisms

---

## 5. Business Rules (Proposed)

The client does not provide detailed business rules; the rules below are **proposed by the team** and must be validated before implementation.

| # | Proposed Rule | Justification |
|---|---|---|
| RG-01 | A vehicle follows a defined status cycle (e.g. `In Inspection → Cleaning → Available → Reserved → Sold`) | Needed so SignalR notifies consistent transitions |
| RG-02 | Only a Mechanic/Preparer or a higher role can update a vehicle's status via QR scan | Client brief, section 4.B |
| RG-03 | A Mechanic/Preparer does not have access to clients' financial files | Client brief, section 6 (RBAC) |
| RG-04 | Any access to a financial document must be logged (user, date/time, document) | Client brief, sections 4.D and 6 |
| RG-05 | A document can only be uploaded in PDF or image format (jpg/png), with a maximum size to be defined | Client brief, section 4.D |
| RG-06 | AI-generated content cannot be published as-is: human review/editing is mandatory | Client brief, section 4.F |

_To be refined/adjusted during analysis and validated with the client if any doubt remains._

---

## 6. Non-Functional Requirements

| Category | Requirement |
|---|---|
| Performance | Near real-time dashboard update (within a few seconds) after a status change |
| Availability | Application usable during dealership business hours (no formal 24/7 requirement from the client — to be clarified) |
| Usability | Responsive interface; QR scanning usable from a mobile browser without a native app |
| Maintainability | Compliance with `CONTRIBUTING.md` conventions; test coverage ≥ 70% (SonarQube) |
| Scalability | Not specified by the client — assumption: internal use within a single dealership, modest volume |
| Auditability | Mandatory audit trail for access to sensitive documents |
| Legal Compliance | Québec's Law 25 on personal information |

---

## 7. Technical Constraints

| Layer | Required Technology | Role |
|---|---|---|
| Backend (v1) | React + ASP.NET Core Web API  | First version of the backend, initial dynamic interfaces |
| Persistence | Entity Framework Core + PostgreSQL (local Supabase) | Persistence, relations, LINQ, migrations, CRUD |
| Authentication | Clerk + validated JWTs | Hosted sign-in/sign-up and API authentication; local profiles and roles |
| Real-time | SignalR (mandatory) | Real-time server-client communication |
| API | ASP.NET Core Web API + Swagger/OpenAPI | Documented, testable REST endpoints |
| Frontend (evolution) | React | Evolved interfaces, notably QR scanning and dashboard |
| AI | External AI API (chosen by the team) | Vehicle description generation |
| CI/CD | GitLab / Azure DevOps (optional) | Version control, integration/deployment pipeline |

---

## 8. Security and Confidentiality

- Target compliance with Québec's Law 25 on personal information
- TLS/SSL for data in transit; appropriate protection for sensitive documents at rest
- Data minimization
- Audit trail for document access
- Strict RBAC: a Mechanic/Preparer must not have the same access as a Sales/F&A Director
- 2FA enabled at minimum for roles with access to financial data

---

## 9. Multilingual Support

- Minimum languages: French (FR), English (EN), Spanish (ES)
- Technical mechanism: ASP.NET Core's native internationalization/localization (`.resx` resource files or equivalent)
- Elements to localize: labels, menus, validation messages, main interface content
- Easily accessible language selector (e.g. in the application header)

---

## 10. Prioritization (MoSCoW)

| Feature | Priority | Justification |
|---|---|---|
| Inventory CRUD | Must | Core feature, foundation of the project |
| Authentication / RBAC | Must | Explicit client security requirement |
| QR Tracking | Must | Flagship feature explicitly requested |
| Real-time (SignalR) | Must | Mandatory course and client technology |
| Secure Document Management | Must | Explicit security/confidentiality requirement |
| Multilingual FR/EN/ES | Must | Explicit requirement, section 4.I |
| AI Listing Generator | Should | Differentiating feature but not blocking for the MVP |
| Web API + Swagger | Should | Step planned after MVC/Razor (Phase 6) |
| Migration to React | Should | Step planned after the API (Phase 7) |
| Clerk authentication + JWT validation | Must | Identity provider for the React application and protected API |
| 2FA | Should | Mentioned "according to progression" in the client brief |
| CI/CD | Could | Presented as optional in the client brief |
| Creative Extensions | Won't (for now) | To be proposed only after delivering "Must"/"Should" features |

---

## 11. Assumptions and Open Questions for the Client

| # | Question | Status | Client Response |
|---|---|---|---|
| Q1 | What precise statuses should a vehicle follow? | Pending | |
| Q4 | Is the site's default language predefined, or does it depend on the user's browser language? | Pending | |
| Q5 | What is the scope of the audit? | Pending | |

---

## 12. References

- Client Brief — Phineas, Applications Web 3 (420-G63-RO), provided by instructor D. Ahamada
- [`use-cases.md`](./use-cases.md)
- [`data-model.md`](../database/data-model.md)
- [`architecture-backend.md`](../../backend/docs/architecture-backend.md)
- [`wireframes/`](../design/wireframes/)