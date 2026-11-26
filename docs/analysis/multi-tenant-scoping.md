# Multi-Dealership Scope (Tenant) — Phineas

> **Status:** option B confirmed (one site per employee); remaining questions open
> **Related issue:** #81
> **Depends on:** none
> **Blocks:** #77 (vehicle physical location and call number)

---

## 1. Question

The application is described as an internal SaaS for several car dealerships,
but the domain model has no tenant boundary. This document settles what the
tenant unit is, what is scoped by it, and what is global.

## 2. Current state (evidence)

There is no `Site`, `Organization` or tenant concept anywhere in the model.

| Entity | Fields that identify or attribute it | Scoped today? |
|---|---|---|
| `AppUser` | `ClerkUserId`, `Email`, `DisplayName`, `IsActive` | No site at all |
| `Role` | `Name`, many-to-many through `app_user_roles` | Global names, no site |
| `Vehicle` | no owner, no site | No |
| `Client` | `Name`, `Email`, `Phone` | No |
| `Transaction` | `ClientId`, `VehicleId`, `CreatedByUserId`, `DecidedByUserId` | No |
| `Document` | `ClientId?`, `VehicleId?`, `TransactionId?`, no uploader field | No |
| `DocumentAccessLog` | `DocumentId`, `AccessedByUserId`, `Action`, `AccessedAt` | No |
| `Announcement` | `VehicleId`, `CreatedByUserId` | No |
| `VehicleStatusHistory` | `VehicleId`, `ChangedByUserId`, `Note` | No |

Consequences observed:

- Any authenticated user can read every vehicle through `GET /api/v1/vehicles`
  (`AuthorizationPolicies.Any`).
- A Director's role assignment endpoint validates the actor is a Director, but
  not that the target belongs to the same organization.
- Adding a site later requires backfilling a required column on every existing
  row, rewriting every policy, and revisiting locations and call numbers.

## 3. Options

### Option A — single tenant (status quo)

No isolation. Accepted only if Phineas operates exactly one dealership forever.

- Pros: no work now.
- Cons: one shared stock and one shared user directory; contradicts the stated
  multi-dealership SaaS goal; makes Law 25 confidentiality harder to defend;
  expensive to retrofit.

### Option B — `Site` = dealership, one site per user (recommended)

A `Site` row represents one dealership. Each `AppUser` belongs to exactly one
site (`SiteId`). Every operational entity carries a `SiteId`. Reference data
stays global.

- Pros: simple to reason about; one foreign key per table; matches how a
  dealership employee actually works; easy to extend to several sites per user
  later by turning `AppUser.SiteId` into a join table.
- Cons: an employee who works in two dealerships needs two profiles (acceptable
  and common in dealership systems); no cross-site reporting yet.

### Option C — organization hierarchy (organization > sites)

An owning organization groups several sites.

- Pros: supports a corporate level and cross-site reporting later.
- Cons: more entities, more joins, more authorization rules; no requirement
  today; premature.

### Option D — global operational data, isolated reference data only

The inverse of B: share stock, isolate catalogues.

- Rejected: the stock is precisely the confidential operational data; sharing it
  across competing dealerships is unacceptable.

## 4. Comparison

| Criteria | A | B | C | D |
|---|---|---|---|---|
| Matches multi-dealership goal | No | Yes | Yes | No |
| Effort now | None | Medium | High | Low |
| Retrofit cost later | High | Low (if B chosen early) | Medium | High |
| Confidentiality / Law 25 | Weak | Strong | Strong | Weak |
| Cross-site reporting | n/a | Not yet | Yes | n/a |

## 5. Recommendation

Adopt **Option B**: `Site` is the dealership, a user belongs to one site, and
operational records are scoped by `SiteId`.

**Confirmed with the client on 2026-11-24:** an employee works in exactly one
dealership. A single `AppUser.SiteId` column is therefore adopted, not a join
table. The column keeps the door open for several sites per user later without
rewriting the rest of the model.

Explicitly out of scope for now: several sites per user, a corporate level, and
cross-site dashboards.

## 6. Data ownership matrix

| Data | Scope | Rationale |
|---|---|---|
| Vehicle, vehicle status history | Per site | Physical stock of that dealership |
| Client, transaction, installment | Per site | Commercial file belongs to the site |
| Document, document access log | Per site | Confidential financial/personal data (Law 25) |
| Announcement | Per site | Marketing listing for that site's stock |
| Vehicle location / call number | Per site | Physical layout of that lot |
| Make / model reference data | Global | Universal, not dealer-specific |
| Role names (Director, SalesAdvisor, MechanicPreparer) | Global | Same job definitions everywhere |
| User profile | Global identity, per-site membership | One person, possibly several sites |

The make/model reference data being global also means issue #80 must **not**
duplicate it per site.

## 7. Impact by table

| Table | Change |
|---|---|
| `sites` | new |
| `app_users` | add `SiteId` (nullable, then required) |
| `roles` / `app_user_roles` | unchanged, unless roles become per-site |
| `vehicles` | add `SiteId` |
| `clients` | add `SiteId` |
| `transactions` | add `SiteId` |
| `installments` | inherit through financing transaction |
| `documents` | add `SiteId`; consider adding `UploadedById` (currently missing) |
| `document_access_logs` | inherit through document, keep `AccessedByUserId` |
| `announcements` | add `SiteId` |
| `vehicle_status_history` | inherit through vehicle |

Reference data (`VehicleMake`, `VehicleModel`) is unaffected.

## 8. Migration plan (expand / contract)

1. Create `sites` and seed the current dealership (and the development fixture
   site used by the seeder).
2. Add nullable `SiteId` columns; backfill them with the seeded site.
3. Apply indexes and, once the backfill is verified, make the columns required.
4. Add the site filter to every query and policy; then delete nothing.

No destructive step: each phase is independently deployable and reversible.

## 9. Authorization impact

Today policies are role-only (`DirectorOnly`, `DirectorOrSalesAdvisor`, `Any`).
Tenant isolation adds a second dimension: the actor must be in the same site as
the resource.

Recommended mechanics:

- Add a `site_id` claim next to the existing `app_user_id` claim, produced by
  `RoleClaimsTransformation`.
- Resolve the current site once per request (a scoped `ISiteContext`), and have
  services compare it with the entity's `SiteId`.
- Role assignment becomes "Director acting on users of their own site", enforced
  in `AppUserService`, not by a global role check.
- Add the equivalent rule to the SignalR hub so a site cannot subscribe to
  another site's events.

A resource-level check is required: hiding a button is never an authorization
control, and neither is a site filter applied only in the UI.

## 10. Open questions for the client

1. ~~Is one employee ever active in more than one dealership?~~ **Answered
   2026-11-24: no, one employee belongs to exactly one dealership.** Option B
   with a single `AppUser.SiteId` column is adopted.
2. Is a corporate / cross-site view required, even read-only?
3. Who creates and renames sites, and who assigns a user to a site?
4. Confirm reference data (makes, models) is shared globally.
5. Any per-site retention or archival rule for documents and transactions?

## 11. Consequence for issue #77

Locations and call numbers must carry `SiteId` from the start: the uniqueness
rule "one vehicle per spot" only holds inside a site, and a call number such as
`MTL-B03-12` already embeds a site code. Implementing #77 before this decision
would mean refactoring those tables.
