# Payments (Stripe)

## Decision (#60)

Direct sales are paid by card with **Stripe**, through the Stripe Payment Element embedded in the React transaction screen (#62). Card data goes from the customer's browser straight to Stripe: it never reaches the Phineas API, logs or database (Law 25, PCI DSS scope reduced to SAQ A).

Financing transactions are not paid through Stripe; the API only stores the terms provided by the lender (down payment, term, rate, lender) and applies no formula.

## Flow

1. `POST /api/v1/transactions` creates a **Pending** transaction. The vehicle must be Available or Reserved, and the database allows only one pending transaction per vehicle (`ix_transactions_vehicle_pending`).
2. `POST /api/v1/transactions/{id}/payment-session` creates (or reuses, thanks to an idempotency key) a Stripe PaymentIntent for the exact amount, stores its id and returns `clientSecret` and `publishableKey` to the browser.
3. The browser confirms the payment with Stripe.js.
4. Stripe calls `POST /api/v1/payments/stripe/webhook`. The `Stripe-Signature` header is verified with the webhook secret; an unsigned or forged call returns 400. On `payment_intent.succeeded`, the transaction is marked paid **only if the amount received equals its total**. Replays are ignored.

The browser is never trusted to report a payment: only the signed webhook changes `paid_at`.

## Configuration (`Payments:Stripe`)

| Key | Default | Secret |
|---|---|---|
| `Enabled` | `false` (session requests answer 503) | No |
| `SecretKey` | empty (`sk_test_...` / `sk_live_...`) | **Yes** |
| `PublishableKey` | empty (`pk_test_...`) | No |
| `WebhookSecret` | empty (`whsec_...`) | **Yes** |
| `Currency` | `cad` | No |

Local trial with a Stripe test account and the Stripe CLI:

    dotnet user-secrets set "Payments:Stripe:Enabled" "true" --project backend/Phineas.Api
    dotnet user-secrets set "Payments:Stripe:SecretKey" "<sk_test key>" --project backend/Phineas.Api
    dotnet user-secrets set "Payments:Stripe:PublishableKey" "<pk_test key>" --project backend/Phineas.Api
    stripe listen --forward-to http://localhost:5131/api/v1/payments/stripe/webhook
    dotnet user-secrets set "Payments:Stripe:WebhookSecret" "<whsec value printed by stripe listen>" --project backend/Phineas.Api

Test card: 4242 4242 4242 4242, any future date, any CVC.

Production uses the Fly secrets `Payments__Stripe__Enabled`, `Payments__Stripe__SecretKey`, `Payments__Stripe__PublishableKey`, `Payments__Stripe__WebhookSecret`, and a webhook endpoint declared in the Stripe dashboard on `https://<api-host>/api/v1/payments/stripe/webhook` for the `payment_intent.succeeded` event.

## Error codes

| Code | Status |
|---|---|
| `transaction.vehicle_not_sellable` | 409 |
| `transaction.vehicle_already_in_transaction` | 409 |
| `payment.not_allowed` (not a pending unpaid direct sale) | 409 |
| `payment.unavailable` (Stripe disabled or down) | 503 |
| `payment.invalid_webhook` | 400 |

## Director decision (#61)

`POST /api/v1/transactions/{id}/approve` and `POST /api/v1/transactions/{id}/reject` are restricted to the Director.

- Only a **Pending** transaction can be decided (409 `transaction.not_pending`). The decision is written with a conditional `UPDATE ... WHERE status = 'Pending'`, so two directors deciding at the same time cannot both win.
- A rejection requires a reason (1 to 2000 characters).
- When Stripe is enabled, an unpaid direct sale cannot be approved (409 `payment.required`). While Stripe is disabled (no account yet), approval stays possible so the flow can be demonstrated.
- Approval marks the vehicle **Sold** through the vehicle status service, which keeps the status history and the real-time dashboard update: Available goes through Reserved, Reserved goes straight to Sold. A vehicle that went back to inspection or cleaning blocks the approval (409 `transaction.vehicle_not_sellable`).
- A rejection leaves the vehicle status unchanged.