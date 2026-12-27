# Swaragam payment integration sketch

This note tracks the path from the local invoice-request flow toward a hosted Swaragam payment service. A provider-neutral application service and fake-provider contract tests now exist; the HTTP host, durable store, authentication, and provider adapter remain to be designed and built.

## Current shape

The [Swaragam architecture](https://github.com/Ramki-2010/Swaragam/blob/main/docs/ARCHITECTURE.md) describes a local audio-analysis pipeline: vocal isolation, pitch extraction, feature modeling, and raga scoring. This repository is a separate workstream with a static invoice-request page, C# Playwright UI tests, and a `TransactionWorkflow.Payments` application-service project. The payment service is not yet hosted as an HTTP API.

## Possible boundary

If Swaragam gains a hosted experience, keep payment orchestration outside the audio-analysis pipeline:

```text
Swaragam client
    | choose a plan or paid operation
    v
Swaragam application API
    | authenticate account, resolve server-side price,
    | create an idempotent payment attempt
    v
Payment provider adapter  ---->  provider
    ^                                |
    | signed event / status sync     | result
    +--------------------------------+
```

The browser flow explores the user's entry point. `PurchaseService` now establishes an application boundary: it receives a product ID and idempotency key, reads server-configured product pricing, reserves a purchase through `IPurchaseStore`, and requests a hosted checkout through `IPaymentProvider`. The HTTP endpoint, authentication integration, durable store, provider adapter, and payment state updates remain future layers.

## Candidate safeguards

1. **Keep price authoritative on the server.** The browser should identify a plan or operation; the service should resolve amount and currency from trusted configuration.
2. **Make retries idempotent.** Define an idempotency key and how long a payment attempt can be reused.
3. **Let the service own transaction state.** Reconcile signed provider events or provider status checks; let the browser reflect the service's transaction state.
4. **Keep payment credentials outside the Swaragam application.** Use the provider's hosted or tokenized flow so raw card details stay with the provider.
5. **Make status observable without exposing secrets.** Support records should carry transaction identifiers and state transitions while keeping card data and payment tokens out of logs.

## Questions to resolve before an API

- What is being charged for: subscription, one-time report, or another capability?
- Which account identity and authorization model will a hosted Swaragam use?
- Which provider, regions, currencies, refunds, and tax rules apply?
- Is confirmation synchronous, asynchronous, or both?
- What are the allowed transaction states and terminal outcomes?
- How are duplicates, timeouts, cancellations, refunds, and provider outages reconciled?
- What data is retained, for how long, and which support roles can see it?

The local amount field currently exercises input behavior. The future request schema should reflect the product and pricing decisions above.

## Implementation sequence and current progress

1. **Product and charge model — open.** Decide what is sold, where, in which currency, and how refunds and entitlements work.
2. **Provider-neutral service boundary — implemented in this iteration.** `PurchaseService` resolves catalog price, reserves the account-scoped idempotency key through a store contract, and delegates checkout creation to a provider contract.
3. **Fake-provider contract tests — implemented in this iteration.** Tests cover server-owned price, repeat requests, unknown products, conflicting reuse of a key, and retry after a simulated provider failure.
4. **HTTP API and durable store — next.** Bind account identity from server authentication, validate request shape, persist purchase reservations with a database uniqueness constraint, and test the HTTP contract.
5. **Provider adapter and lifecycle — after provider selection.** Implement sandbox checkout, signature/webhook verification, reconciliation, refunds, and terminal purchase-state updates.

See the detailed [hosted payments, authentication, storage, coupon, and PRO plan](hosted-payments-plan.md) for proposed routes, records, states, acceptance checks, and open product decisions. Capture evidence at every step; the service should own the terminal transaction state shown to the user.

## Related work

- [Swaragam](https://github.com/Ramki-2010/Swaragam): the research application this payment-flow exploration may support as it moves toward hosted use.
- [JARVIS](https://github.com/Ramki-2010/JARVIS): another personal project, focused on local-first automation.


## Provider research and current progress

**Research checked 2026-12-26.** The public [Swaragam main branch](https://github.com/Ramki-2010/Swaragam/tree/main) documents the audio-analysis/research pipeline and does not expose an app client, application API, or backend payment endpoint. The separate transaction repo now has an application-service contract and tests, but it is not connected to an app route or live payment flow.

### Provider paths

- **Razorpay is a candidate for an India-first launch, subject to merchant eligibility and product decisions.** Its Standard Checkout flow has the server create an order, the client open checkout with that order ID, and the server verify the returned signature and reconcile payment status. See [Razorpay Standard Checkout](https://razorpay.com/docs/payments/payment-gateway/web-integration/standard/integration-steps).
- **Stripe Checkout is an alternative if the merchant account can use Stripe in the intended country and market.** Checkout Sessions can use hosted or embedded checkout; hosted checkout is the simpler first integration. Stripe says new India accounts are invite-only and international payment eligibility has additional requirements, so availability should be confirmed before choosing it. See [Stripe Checkout](https://docs.stripe.com/payments/checkout) and [Stripe India availability](https://support.stripe.com/questions/accepting-international-payments-from-stripe-accounts-in-india).

No provider is selected yet. The project has not established the seller entity, launch region, charge model, currencies, or merchant account eligibility. Do not put provider-specific code in the app until those inputs are settled.

### Proposed transaction path

1. The authenticated app asks its backend to create a purchase for a server-known product or operation. The backend determines amount and currency; the client cannot set the payable amount.
2. The backend creates a local purchase/payment-attempt record and a provider order or checkout session. The browser receives only the checkout details needed to continue.
3. The browser return page displays a pending state and asks the backend for the purchase status. A success redirect alone does not prove payment.
4. The backend verifies provider signatures and handles provider events. For Razorpay, verify the webhook HMAC, deduplicate deliveries using the event ID, and acknowledge only after safely recording the event. For Stripe, verify the signature against the raw request body and use events to complete asynchronous fulfillment. See [Razorpay Webhooks](https://razorpay.com/docs/webhooks) and [Stripe Webhooks](https://docs.stripe.com/webhooks).
5. A single backend state transition grants the paid capability only after provider-confirmed success. Store provider references and state history, but never raw card data or secrets in the app database or logs.
6. Add a reconciliation path for delayed events, timeouts, and mismatched client/server status.

### Test plan and evidence

The GitHub Actions run [51992290999](https://github.com/Ramki-2010/transaction-workflow-validation/actions/runs/51992290999) passed **30 tests, 0 failed, 0 skipped** on 2026-12-26: 25 existing UI cases and 5 new purchase-service contract tests. The contract tests use a fake provider; no payment API, provider account, or webhook endpoint is connected.

Before connecting a live provider, add backend/contract tests for:

- unknown product and client-submitted price tampering;
- unauthenticated or wrong-account purchase access;
- success, decline, cancellation, and pending/late confirmation;
- invalid signatures, duplicate and out-of-order events, and event replay;
- provider timeout followed by retry without duplicate charge or entitlement;
- webhook retry/reconciliation and a duplicate fulfillment attempt;
- secret and payment-data redaction in logs.

Run provider sandbox scenarios after a backend adapter exists. Razorpay documents Test Mode as simulated transactions that do not move real money; use it for order, checkout, and callback validation before any live-mode setup. See [Razorpay Sandbox](https://razorpay.com/docs/api/sandbox-setup).

### Decisions needed to start app integration

- App repository, client framework, and backend stack/API location.
- Paid product: one-time purchase, subscription, or another operation; entitlement and refund behavior.
- Launch country, supported currencies, tax handling, and the merchant entity/account.
- Provider account eligibility and selection.

Once the app stack and product decisions are known, the next code step is an authenticated HTTP endpoint and durable store around the service boundary, followed by API-level tests and one provider sandbox adapter.