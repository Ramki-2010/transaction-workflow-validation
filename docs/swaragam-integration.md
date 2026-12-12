# Swaragam payment integration sketch

**Status: exploration only.** This note connects the current local flow to a possible hosted Swaragam direction. It is not an API specification, and no service integration exists today.

## What exists today

The [Swaragam architecture](https://github.com/Ramki-2010/Swaragam/blob/main/docs/ARCHITECTURE.md) describes a local audio-analysis pipeline: vocal isolation, pitch extraction, feature modeling, and raga scoring. It has no payment API or transaction service. This repository is separate and contains a static invoice-request page plus C# Playwright UI tests. The page validates browser input and displays a local accepted state; it cannot create, store, or settle a transaction.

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

This browser prototype is useful for discussing the user-facing start of that flow. It is not the client or service boundary shown above yet.

## Design constraints worth keeping

1. **The browser should not be authoritative for price.** A future request should identify a server-defined plan or operation; the service should resolve amount and currency from trusted configuration.
2. **Retries must not silently create another charge.** Define an idempotency key and how long an attempt remains reusable before implementing retry behavior.
3. **A browser redirect is not final settlement evidence.** The service should own transaction state and reconcile signed provider events or provider status checks.
4. **Keep payment credentials out of the Swaragam application.** Use the provider's hosted or tokenized flow; do not collect or persist raw card details in this system.
5. **Make states observable without leaking secrets.** Support logs need transaction identifiers and transitions, not card data or payment tokens.

These are design principles to evaluate, not implemented controls.

## Questions to resolve before an API

- What is being charged for: subscription, one-time report, or another capability?
- Which account identity and authorization model will a hosted Swaragam use?
- Which provider, regions, currencies, refunds, and tax rules apply?
- Is confirmation synchronous, asynchronous, or both?
- What are the allowed transaction states and terminal outcomes?
- How are duplicates, timeouts, cancellations, refunds, and provider outages reconciled?
- What data is retained, for how long, and which support roles can see it?

Until these choices are made, the local amount field is only a way to exercise input behavior. It should not be copied into a production request schema.

## Suggested implementation sequence

1. Agree the hosted product and charge model.
2. Write a small API contract with explicit request, response, error, and state-transition examples.
3. Add contract tests against a fake provider, including timeout, decline, duplicate retry, and delayed confirmation.
4. Implement server-owned pricing and idempotent payment attempts.
5. Add provider callback verification and reconciliation tests.
6. Only then connect a provider's test environment and build the hosted client path.

Each step should leave an auditable result; the page's accepted state is not evidence of a completed payment.

## Relationship to other projects

- [Swaragam](https://github.com/Ramki-2010/Swaragam): the research application this exploration may support if it moves toward a hosted product.
- [JARVIS](https://github.com/Ramki-2010/JARVIS): a separate local-first automation project; it is related through engineering practice, not through code or runtime dependencies.




