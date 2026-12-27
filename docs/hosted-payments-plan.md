# Hosted payments, PRO, and coupons plan

**Status:** planning  
**Last reviewed:** 2026-12-27

This plan builds on the provider-neutral `PurchaseService` in this repository. It does not assume that Swaragam already has an app backend. Keep payment and entitlement work in an application service; keep the audio-analysis pipeline independent.

## Decisions still open

These product and deployment inputs need an owner decision before implementation:

- Which repository and client will host the Swaragam app, and whether its backend will use C#/.NET.
- Account identity provider and account-linking rules.
- Seller/merchant entity, launch country, supported currencies, tax and refund rules, and provider eligibility.
- What PRO unlocks in the app and whether billing should begin monthly only or include an annual option.
- Whether to offer a free trial, a grace period after failed renewal, and when access ends after cancellation.
- Coupon eligibility, duration, stacking, usage limits, and refund behavior.
- Production database, hosting environment, and secret-management service.

If the backend remains C#, choose a supported .NET LTS version when the host is implemented. The current service project targets .NET 8; Microsoft currently lists .NET 10 as active LTS through November 14, 2028, while .NET 8 support ended November 10, 2026. Recheck the [official .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) before creating the host and plan an upgrade as part of that work.

## 1. HTTP hosting and authentication

### Proposed boundary

If the app backend stays in C#, host the application service in ASP.NET Core. Keep route handlers thin: authenticate, validate input, call application services, and map domain outcomes to HTTP responses. Do not put provider SDK logic or pricing decisions in the client.

| Route | Purpose | Request and response rules |
|---|---|---|
| `GET /api/v1/products` | Return purchasable products and public prices | Data comes from server configuration; include currency and billing cadence where relevant. |
| `POST /api/v1/purchases` | Start a one-time checkout | Accept `productId`, optional coupon code, and an idempotency key. Derive account ID from the authenticated principal. Return purchase ID, pending state, checkout URL, and expiry if available. |
| `GET /api/v1/purchases/{purchaseId}` | Read purchase state | Enforce account ownership; never treat a client redirect as payment confirmation. |
| `POST /api/v1/coupons/quote` | Preview a coupon against a product | Authenticate and return the server-calculated subtotal, discount, total, currency, and explanation. A quote is not a reserved redemption or payment. |
| `POST /api/v1/subscriptions/checkout` | Start PRO subscription checkout | Accept plan ID, coupon if eligible, and idempotency key; derive account and price server-side. |
| `GET /api/v1/me/subscription` | Read the caller’s effective PRO state | Return internal status, entitlement, current period end, and next action without exposing provider secrets. |
| `POST /api/v1/subscriptions/{id}/cancel` | Request cancellation | Check ownership; record immediate vs period-end choice according to the product policy. |
| `POST /api/v1/webhooks/{provider}` | Receive provider events | Verify the provider signature against the unmodified request body, deduplicate the event, persist it, and return promptly. Process side effects from a durable queue/outbox. |

Do not accept `accountId`, amount, currency, PRO entitlement, or provider status as authoritative client fields. The webhook route authenticates with provider signature verification rather than the user session. Use TLS, bounded request sizes, rate limits on user routes, structured request IDs, and secrets from the deployment secret manager. Keep provider credentials and webhook secrets out of source, client bundles, and logs.

### Authentication plan

1. Reuse the app’s established identity provider if one exists. Otherwise choose an OIDC-compatible provider before implementation; do not create a password system inside the payment service.
2. Map the verified identity subject to one internal account ID. The purchase service receives that trusted ID from server middleware, never from JSON supplied by the browser.
3. Apply owner checks to purchase and subscription reads/cancellations. Keep administrative support access separate, explicit, and auditable.
4. Test missing, expired, malformed, and valid tokens, plus cross-account access attempts.

## 2. Durable storage and transaction lifecycle

Use a relational database as the initial persistence candidate because purchase, coupon, subscription, and webhook updates need transactions and uniqueness constraints. PostgreSQL is a candidate, not a final choice; match the app’s hosting environment and operating knowledge before selecting it.

### Initial records

| Record | Minimum fields | Important constraints |
|---|---|---|
| Product/plan | ID, type, amount in minor units, ISO currency, cadence, active flag, version | Server-owned; preserve the version used when checkout starts. |
| Purchase | ID, account ID, product/version, subtotal, discount, total, currency, idempotency key, internal state, provider references, timestamps | Unique `(account_id, idempotency_key)`; unique provider payment/order references when present. |
| Subscription | ID, account ID, plan/version, internal status, provider subscription reference, current period start/end, cancel-at-period-end, timestamps | Unique provider subscription reference; enforce one effective PRO subscription per account unless product rules explicitly allow more. |
| Coupon | Normalized code, type/value, currency where needed, validity window, product/plan scope, usage caps, recurrence policy, active flag | Unique normalized code; validate all dates and limits on the server. |
| Coupon redemption | Coupon, account, purchase/subscription, reserved/consumed/released state, timestamps | Constraints must prevent concurrent use from exceeding per-account and global caps. |
| Provider event inbox | Provider, event ID, payload hash/reference, received/processed times, outcome | Unique `(provider, event_id)` to make webhook retries safe. Do not keep unnecessary sensitive payload data. |
| Outbox/job | Event type, aggregate ID, payload/version, retry state | Enables safe asynchronous entitlement updates, email, and reconciliation work after database commit. |

Reserve a purchase row before calling a provider. Reuse its stable purchase ID as the adapter’s retry key where supported; when a provider lacks a matching idempotency feature, the adapter must reconcile by provider reference before issuing another checkout. A database uniqueness constraint, not an in-process lock, protects multiple app instances.

Keep internal states provider-neutral. A possible one-time purchase lifecycle is `checkout_pending -> payment_pending -> paid`, with terminal `failed`, `cancelled`, `expired`, and `refunded` outcomes. Define allowed transitions centrally and record transition time/reason. Grant paid access only from verified server-side payment evidence.

For webhook processing, save the unique event record and enqueue work in one database transaction, then acknowledge. Process events idempotently, tolerate duplicates and out-of-order delivery, and reconcile stale pending records against the provider API. Never store raw card data.

## 3. Coupon discounts

### Suggested first release

Start with a small, predictable ruleset:

- Percentage discount with an explicit maximum discount, or fixed amount in one currency.
- Scope each coupon to specified products or plans.
- UTC start/end times, global redemption cap, and per-account cap.
- Default to one coupon per checkout and no coupon stacking.
- Make recurring duration explicit: first invoice only, a fixed number of invoices, or all eligible invoices.
- Do not allow a coupon to reduce a payable amount below zero; show the final amount and currency before checkout.
- Treat coupon-code matching as case-insensitive after trimming; retain a normalized lookup value and a display value.

These are recommended starting rules, not settled commercial terms. Decide whether coupons are for everyone, new accounts only, selected accounts, or a campaign cohort. Also decide whether refunds restore a coupon redemption and whether a failed/abandoned checkout releases a reservation.

### Calculation and redemption flow

1. Client submits product/plan ID and coupon code, never a claimed amount or discount.
2. Server loads current catalog price and coupon rules, checks eligibility, then returns a quote with subtotal, discount, total, currency, and expiry.
3. On checkout creation, revalidate the quote and atomically reserve coupon capacity with the purchase/subscription attempt. The quote alone does not consume a use.
4. Confirm redemption when the first qualifying payment is provider-confirmed. Release it after a terminal failed/cancelled/expired attempt according to the policy.
5. For subscriptions, snapshot the applied coupon and duration in the subscription record. Later plan changes must follow an explicit preserve/remove/recalculate rule.
6. Keep coupon code out of broad analytics and logs; use coupon ID and a redacted value where troubleshooting requires correlation.

Test valid and expired codes, currency/product mismatch, account eligibility, cap reached, race at the final available redemption, retry with the same key, cancellation, refund, rounding in minor units, and each recurring-duration rule.

## 4. PRO subscription model

Keep subscription billing separate from one-time purchase state, but use the same account, catalog, provider adapter, webhook inbox, and audit approach. A provider-managed recurring plan is the likely first model for a fixed PRO tier, subject to merchant eligibility and the selected provider. Razorpay documents fixed recurring plans and subscription lifecycle events; see [Razorpay Subscriptions](https://razorpay.com/docs/payments/subscriptions), [subscription webhooks](https://razorpay.com/docs/webhooks/subscriptions), and [test subscription flows](https://razorpay.com/docs/my/payments/subscriptions/test).

### Product and access rules to decide

- Define the exact PRO entitlements, feature limits, and whether paid access applies across devices for the same account.
- Decide monthly and/or annual billing, price per currency, taxes, trial availability, and whether plan changes prorate.
- Choose whether cancellation takes effect immediately or at the end of the paid period. Recommended default: period-end cancellation with access through the paid-through date.
- Choose a renewal failure policy and grace period. Avoid granting indefinite access on a `past_due` status.
- Define refund handling, chargebacks, account deletion, and what happens when the provider subscription is paused or halted.

### Internal lifecycle and access

Map provider-specific states into a small internal state model such as `pending`, `active`, `past_due`, `cancel_at_period_end`, `canceled`, `expired`, and `paused`. Keep a provider subscription ID and billing period boundaries, but compute the app’s PRO entitlement from internal records. Do not grant PRO from a checkout success page; activate it after a verified payment/subscription event or server-side status check. For cancellation at period end, retain access only until the recorded paid-through timestamp.

Process activation, successful renewal, failed renewal, recovery, plan change, pause/resume, cancellation, refund, and chargeback events idempotently. Send receipts and renewal/failure notices from backend jobs after state is committed. Give users a billing screen with current plan, renewal date, payment state, and a clear cancel/manage action.

## 5. Build order and acceptance checks

1. **Resolve decisions:** app/backend location, identity provider, merchant/provider eligibility, PRO entitlements/pricing, coupon rules, tax/refund policy.
2. **Host the existing service:** select supported runtime, add health checks and configuration, wire authenticated account identity, and expose product/purchase/status routes.
3. **Add durable persistence:** migrations, transaction repository, unique idempotency constraints, provider event inbox, outbox, and reconciliation job.
4. **Add coupon quotes/reservations:** calculate server-side; cover limits, concurrency, retries, and refund policy.
5. **Add PRO subscription records and entitlement projection:** map lifecycle events into internal states, support user cancellation, and expose account status.
6. **Add one provider adapter:** sandbox checkout and webhooks, then provider-specific failure/retry scenarios. Do not enable production keys until sandbox and operational checks pass.

Acceptance requires unit tests for transition and pricing rules; HTTP integration tests for auth, ownership, validation, and idempotency; database tests for unique-key and concurrent coupon constraints; webhook tests for signatures, duplicates, ordering, and retry; subscription tests for renewal, failure, recovery, and cancellation; and provider sandbox evidence for purchase and subscription flows. Record build/test run URLs and test counts in [the execution log](test-cases.md) after each implementation slice.

## References checked

- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [Razorpay Subscriptions](https://razorpay.com/docs/payments/subscriptions)
- [Razorpay subscription webhook events](https://razorpay.com/docs/webhooks/subscriptions)
- [Razorpay subscription test flows](https://razorpay.com/docs/my/payments/subscriptions/test)
