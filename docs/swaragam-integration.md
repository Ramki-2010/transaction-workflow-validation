# Swaragam payment integration sketch

This note outlines a possible path from the local invoice-request flow to a hosted Swaragam payment service. The current implementation begins at the browser; the service contract remains to be designed.

## Current shape

The [Swaragam architecture](https://github.com/Ramki-2010/Swaragam/blob/main/docs/ARCHITECTURE.md) describes a local audio-analysis pipeline: vocal isolation, pitch extraction, feature modeling, and raga scoring. This repository is a separate workstream with a static invoice-request page and C# Playwright UI tests. The tests cover input validation and user-visible states.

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

The current browser flow explores the user's entry point. The application API, provider adapter, and transaction lifecycle are the next design and implementation layers.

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

## Suggested implementation sequence

1. Agree the hosted product and charge model.
2. Write a small API contract with explicit request, response, error, and state-transition examples.
3. Add contract tests against a fake provider, including timeout, decline, duplicate retry, and delayed confirmation.
4. Implement server-owned pricing and idempotent payment attempts.
5. Add provider callback verification and reconciliation tests.
6. Connect a provider's test environment and build the hosted client path.

Capture evidence at every step; the service should own the terminal transaction state shown to the user.

## Related work

- [Swaragam](https://github.com/Ramki-2010/Swaragam): the research application this payment-flow exploration may support as it moves toward hosted use.
- [JARVIS](https://github.com/Ramki-2010/JARVIS): another personal project, focused on local-first automation.

