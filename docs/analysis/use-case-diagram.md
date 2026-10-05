# Use Case Diagram — Phineas

> Related documents: [`requirements.md`](./requirements.md) · [`use-cases.md`](./use-cases.md)
> Source file: [`use-case-diagram.vpp`](../diagrams/use-case-diagram.vpp) (Visual Paradigm)

![Use Case Diagram](../diagrams/use-case-diagram.jpg)

## Actors

| Actor | Description |
|---|---|
| F&A Director | Manages the team, approves transactions, has full inventory and document oversight |
| Sales Advisor | Manages client relationships, listings, and QR-based vehicle lookup |
| Preparer (Mechanic/Preparer) | Prepares vehicles physically, updates status via QR scan |
| AI API | External system used to generate vehicle listings |

## Use Cases

| Use Case | Primary Actor(s) | Includes |
|---|---|---|
| Log In | All actors | — |
| Create Staff Account | F&A Director | Log In |
| Manage Vehicle Inventory | F&A Director, Sales Advisor | Log In |
| Scan QR Code & Update Status | Preparer, Sales Advisor, F&A Director | Log In, View Real-Time Dashboard |
| View Real-Time Dashboard | All actors | Log In |
| Upload & Manage Secure Documents | F&A Director, Sales Advisor | Log In |
| Generate AI Vehicle Listing | Sales Advisor | Log In; calls AI API |
| Approve/Reject Transaction | F&A Director | Log In |
| Switch Interface Language | All actors | — |

## Notes

- **Log In** is a precondition for every other use case — all actors must authenticate first. Each use case includes it via `<<include>>`.
- **Scan QR Code & Update Status** includes **View Real-Time Dashboard**, since a status change always triggers a real-time update broadcast to connected dashboards via SignalR.
- **Create Staff Account** and **Approve/Reject Transaction** are restricted to the F&A Director, reflecting the RBAC rules defined in `requirements.md` (RG-02, RG-03).
