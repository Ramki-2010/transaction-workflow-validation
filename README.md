# Swaragam payment-flow exploration

A separate engineering workstream around a question that may matter if [Swaragam](https://github.com/Ramki-2010/Swaragam) grows from a local research tool into a hosted service: where should payment handling sit, and what must the browser and service agree on?

The repo now has two connected slices: the local invoice-request screen with its C# Playwright suite, and a provider-neutral C# purchase application service with fake-provider contract tests. It is an application boundary, not yet a hosted HTTP API.

## Why this exists

[Swaragam's current architecture](https://github.com/Ramki-2010/Swaragam/blob/main/docs/ARCHITECTURE.md) focuses on extracting and comparing musical features from Carnatic vocal recordings. Payment handling belongs to a different boundary. Before coupling those concerns, I wanted a concrete flow to examine: a person enters an invoice reference and amount, sees why an invalid request was rejected, and can correct it. Those details give me a starting point for reasoning about a future service contract, retries, and transaction state.

The screen validates values in the browser and displays a local accepted state. In a hosted version, price and transaction state should come from a service rather than from a value the browser can change.

## Relationship to Swaragam

This is part of the broader Swaragam product exploration, kept in a separate repository from the audio-analysis code. The separation lets the research pipeline remain focused while the payment boundary is worked out.

A possible hosted path is:

```text
Swaragam experience -> application API -> payment provider
                           ^
             this repository explores the user-facing flow
```

The local flow remains a browser-only demo. The new application service accepts a product ID and idempotency key, resolves price through an injected catalog, reserves a purchase through a store interface, and asks a provider interface to create hosted checkout. HTTP hosting, authentication wiring, and a durable transaction store are still to be added. [`docs/swaragam-integration.md`](docs/swaragam-integration.md) records the design questions and a sequence for developing that path.

## What is here today

- A static local invoice-request screen with required-field, format, amount-range, and decimal-precision checks.
- Clear error and accepted states, including `aria-invalid` updates and a recoverable validation path.
- C# Playwright tests using NUnit, accessible labels, and a small Page Object.
- Seventeen behavior requirements linked to 25 parameterized UI test cases.
- A provider-neutral purchase service with server-catalog pricing, purchase reservation, and a hosted-checkout provider interface.
- Five fake-provider contract tests for price authority, retries, idempotency conflicts, unknown products, and provider failure recovery.
- A test strategy and issue template for capturing reproducible failures.

The minimum amount is `0.01`; the maximum is `100000.00`; both ends are inclusive. These values exercise the demo. Define production limits with the future API contract.

## What I am thinking through next

The application-service contract and fake-provider tests are now in place. The next engineering work is to add an HTTP host that gets account identity from authentication, a durable purchase store with unique account/idempotency constraints, and API-level tests. Product, currency, and merchant decisions still need to be settled before a provider adapter is selected.

## How the UI checks are organized

The case matrix in [`docs/test-cases.md`](docs/test-cases.md) states the behavior. `PaymentWorkflowTests` exercises the local page. `PaymentFormPage` keeps browser actions and accessible locators together. This makes it possible to follow a scenario from expected behavior to assertion without hiding the interaction in setup code.

As a structural reference, I reviewed [hippo-digital/playwright-specflow-pom-dotnet](https://github.com/hippo-digital/playwright-specflow-pom-dotnet), which separates scenarios from page interactions in a C# Playwright suite. It uses SpecFlow; this project uses NUnit.

## Current state

On 2026-12-26, GitHub Actions built the solution and passed 30 tests on a hosted Windows runner using .NET 8 and Playwright Chromium: 25 UI cases and 5 provider-neutral purchase contract tests. See the [execution record](docs/test-cases.md#latest-execution-record) and [CI run](https://github.com/Ramki-2010/transaction-workflow-validation/actions/runs/51992290999).

The purchase service is not wired to an HTTP endpoint or persistent database, and no real provider or webhook is connected. Those integration layers remain next.

## Run locally

Requirements: .NET 8 SDK, NuGet access, and PowerShell (`pwsh`). From the repository root:

```powershell
dotnet restore .\TransactionWorkflow.sln
dotnet build .\TransactionWorkflow.sln --no-restore
pwsh .\tests\TransactionWorkflow.UiTests\bin\Debug\net8.0\playwright.ps1 install chromium
dotnet test .\TransactionWorkflow.sln --no-build
```

For Playwright setup details, see [Microsoft Playwright for .NET](https://playwright.dev/dotnet/docs/intro).

## Related work

[Swaragam](https://github.com/Ramki-2010/Swaragam) explores interpretable raga identification; [JARVIS](https://github.com/Ramki-2010/JARVIS) explores a local-first personal automation layer. This repository takes up a related systems question: how to make an external transaction boundary explicit, testable, and safe to evolve.

## License

MIT. See [`LICENSE`](LICENSE).

