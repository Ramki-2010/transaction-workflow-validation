# Local-first and API-independent purchase workflow

**Status:** research and proposal  
**Last reviewed:** 2026-12-27  
**Related plan:** [Hosted payments, PRO, and coupons](hosted-payments-plan.md)

## Goal

Keep Swaragam's core app useful without an account, backend, or payment-provider API. Treat purchase and PRO access as an optional workflow around the app, rather than a prerequisite for audio analysis.

“API-independent” here means the app does not need to call a payment or licensing API to do its core work. It does **not** mean an online payment can be confirmed with no outside service: the customer still pays through a bank/provider, and someone or something must verify that payment before granting paid access.

## Research notes

### Dashboard-managed links can start without an app integration

Razorpay documents Payment Links created either in its Dashboard or through an API. A merchant can create and share a link without a website/app; Payment Link-specific webhook events are a separate optional integration. See [Razorpay Payment Links](https://razorpay.com/docs/my/payments/payment-links) and its [Payment Links API and Dashboard guide](https://razorpay.com/docs/api/payments/payment-links).

For recurring billing, Razorpay documents plan and subscription creation through the Dashboard or APIs, with subscription links that send customers to provider-hosted checkout. See [Razorpay Subscriptions](https://razorpay.com/docs/payments/subscriptions) and [create subscriptions via links](https://axisbank-docs.razorpay.com/payments/subscriptions/create-subscription-links).

This creates a usable manual path: the app can show an upgrade/help page, an operator creates a one-time link or subscription link in the provider Dashboard, and the customer pays on the provider's hosted page. The operator checks provider status and issues or renews an app entitlement. That avoids building an app-to-provider API integration for the first release, but it adds human reconciliation and does not give the app automatic payment status.

A payment return page or screenshot is not proof of payment. Confirm status in the provider's merchant Dashboard before issuing a license. If automatic, timely access and renewals become a requirement, add a verified webhook/API integration later. Razorpay distinguishes callbacks from server-to-server webhooks and advises using webhooks for server-side status tracking: [Razorpay Webhooks](https://razorpay.com/docs/webhooks).

### Offline entitlements need a trust model

If PRO features must work offline, the app needs locally verifiable entitlement data. A proposed license file/token can carry a license ID, plan/feature set, issue time, start/end time, and key ID. A separate trusted signing tool signs it with a private key; the app ships only the matching public verification key and checks the signature locally. Never put a payment-provider secret or license-signing private key in the app.

This can provide offline verification, but it has tradeoffs:

- Revocation and chargeback response cannot be immediate while a device stays offline.
- A subscription needs entitlement renewal. Under a manual workflow, an operator issues a new signed license after confirming renewal, and the user imports it.
- Local device clocks can be changed; strict offline expiry cannot be made equivalent to a trusted online clock.
- Device transfers, reinstalls, account sharing, and lost license files need a support policy.
- Public-key rotation must allow old licenses to verify during a defined transition.

Avoid implementing custom license encryption. The proposal is a signed entitlement whose claims can be read but whose authenticity is verified cryptographically. The signature and expiry provide integrity; they do not conceal personal data.

### Independent app workflow and payment workflow are separate

The audio-analysis workflow can remain local: import recording, analyze, view/export results, and keep working without sign-in. Payment/PRO activation can be a separate step that adds entitlement flags to the local app. The payment flow should not upload recordings or analysis data.

A manual provider Dashboard flow is most suitable for a small initial pilot. It is not a good long-term plan if many customers need prompt activation, repeated coupon checks, self-service cancellation, or automatic renewal-state changes. At that point, API integration or an app-store billing system (if a mobile store is chosen) will reduce manual work and provide timely state sync.

## Proposed workflows

### A. Local app use

1. Install and open Swaragam without account creation.
2. Analyze local audio and store project files on the device (with explicit import/export and backup behavior).
3. Show available PRO features and their current entitlement state.
4. If the app is offline, allow free/local features. Do not block core analysis on payment service availability.

### B. One-time PRO purchase without app payment APIs

1. App opens a static “Upgrade / contact” page or displays support instructions. The link must not contain personal or sensitive data.
2. Customer requests a one-time purchase and provides only the contact details needed for fulfillment.
3. Operator creates a fixed-amount Payment Link in the provider Dashboard and sends the hosted link.
4. Operator confirms the paid state in the merchant Dashboard; a customer screenshot or redirect alone does not qualify.
5. Operator issues a signed license file with plan/features and an expiry or perpetual term according to policy.
6. Customer imports the license file. App verifies signature and claims locally and records activation state. No audio files leave the device.
7. Operator records a minimal fulfillment entry (license ID, purchase reference, status, issue date) for support and refund/revocation reconciliation.

### C. PRO subscription without app payment APIs

1. Operator creates a PRO billing plan and subscription link through the provider Dashboard.
2. Customer authorizes recurring billing on provider-hosted checkout.
3. On each billing/renewal cycle, operator checks provider subscription status and payment events in the Dashboard.
4. After confirmed active/paid state, operator issues a renewed signed entitlement for a defined offline validity period.
5. On failed renewal/cancellation/refund/chargeback, operator follows the written grace and expiry policy, then issues no further entitlement or revokes when the device next imports/validates a new license.

This option can operate without an app integration, but each renewal has manual effort and delayed device updates. Estimate support load before selecting a monthly cadence. A perpetual purchase or a longer renewal period is operationally simpler for an offline license, while a shorter subscription period gives the user less time between billing and entitlement refresh. These are product choices, not assumed pricing decisions.

### D. Optional hybrid path

Keep the local app and signed entitlement format, then add a small online account/entitlement sync service later. The app can continue local analysis during an outage and sync entitlement state when online. This service would need the API/auth/storage plan in [hosted-payments-plan.md](hosted-payments-plan.md). It can automate activation and subscription changes without moving analysis data to the server.

## Coupon handling in an independent workflow

Without an app API, do not promise real-time eligibility, shared use caps, or a secure coupon quote inside the offline client. A local code can be copied, replayed, or edited. Keep coupon validation at the provider Dashboard/operator step:

- Operator verifies the coupon policy from a controlled campaign list before creating the discounted fixed-amount link.
- Record coupon ID, account/license reference, discount, and redemption status in a restricted ledger.
- Use a manual usage counter for a small pilot; it is not concurrency-safe for a public promotion.
- If the app itself accepts a coupon while offline, treat it as a display or request hint only. The provider-side amount and operator validation determine the payable amount.
- Do not encode a discount as a trusted license claim until the paid total has been confirmed.

Move coupon eligibility and redemption to a server/database before running public campaigns with scarce or per-user limits.

## Security and support rules

- Keep provider Dashboard access behind MFA and restrict it to named operators.
- Keep license signing on a separate admin tool or protected workstation; store and back up private signing keys securely.
- Bind a license to a pseudonymous account/license ID where possible, not to audio content. Decide if device binding is necessary; it increases support burden.
- Include key ID, license ID, plan/feature claims, issue time, and expiry in signed data. Use a versioned format and reject unknown/invalid signatures.
- Use expiry and grace periods that match the billing policy. Do not represent offline verification as immediate revocation.
- Maintain a minimal audit ledger for link creation, paid confirmation, license issue/renewal, refund, and support action.
- Do not email, log, or commit private signing keys, provider keys, raw payment data, or audio files.

## To-do list

### Decisions

- [ ] Choose the app platform and confirm that core analysis can remain local.
- [ ] Decide if launch is free/local-first, one-time license, subscription, or a staged combination.
- [ ] Define PRO features, license duration, renewal cadence, grace period, cancellation, refunds, and chargeback behavior.
- [ ] Choose merchant/provider eligibility and confirm Dashboard Payment Links and Subscriptions are available for the seller account and target market.
- [ ] Decide whether an account is required for fulfillment and how much customer information is collected.
- [ ] Decide coupon rules and whether launch promotions will be manual-only.

### Prototype

- [ ] Write a one-page operator runbook for link creation, payment confirmation, license issue, renewal, refund, and support.
- [ ] Design a versioned signed license schema; select a maintained signing library/standard before implementation.
- [ ] Build a small offline verifier that checks valid, expired, altered, unsupported-version, and rotated-key license cases.
- [ ] Add an import/export entitlement screen to a prototype app without adding any provider API call.
- [ ] Test reinstall, backup/restore, device transfer, clock rollback, and offline expiration behavior.
- [ ] Create test-mode provider links and exercise one-time payment plus subscription activation/renewal/cancellation manually.
- [ ] Measure how many operator actions and minutes are needed per purchase/renewal; use that to decide whether manual operations are sustainable.
- [ ] Test coupon amount calculations and the restricted redemption ledger with duplicate and concurrent operator requests.

### Before a public release

- [ ] Define incident response for compromised signing keys and publish a key-rotation/replacement path.
- [ ] Define refund/chargeback handling and when a local license loses eligibility.
- [ ] Review privacy, consumer terms, tax, and subscription disclosures for the actual launch countries.
- [ ] Decide the threshold that triggers moving manual fulfillment to authenticated API/webhook automation.
- [ ] Keep a provider-independent entitlement model so an eventual provider change does not affect local analysis projects.

## Research references checked 2026-12-27

- [Razorpay Payment Links: create via Dashboard or API](https://razorpay.com/docs/my/payments/payment-links)
- [Razorpay Payment Links API and events](https://razorpay.com/docs/api/payments/payment-links)
- [Razorpay subscription plans](https://razorpay.com/docs/payments/subscriptions)
- [Razorpay subscription links](https://axisbank-docs.razorpay.com/payments/subscriptions/create-subscription-links)
- [Razorpay webhook guidance](https://razorpay.com/docs/webhooks)
