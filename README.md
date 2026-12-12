# Swaragam payment-flow exploration

A separate engineering workstream around a question that may matter if [Swaragam](https://github.com/Ramki-2010/Swaragam) grows from a local research tool into a hosted service: where should payment handling sit, and what must the browser and service agree on?

This repository is at the first, deliberately small step. It contains a local invoice-request screen and a C# Playwright suite for its input rules and feedback. It does **not** connect to Swaragam, expose an API, store transactions, or contact a payment provider.

## Why this exists

[Swaragam's current architecture](https://github.com/Ramki-2010/Swaragam/blob/main/docs/ARCHITECTURE.md) is about extracting and comparing musical features from Carnatic vocal recordings. Payment handling belongs to a different boundary. Before coupling those concerns, I wanted a concrete flow to examine: a person enters an invoice reference and amount, sees why an invalid request was rejected, and can correct it. Those details make a useful starting point for thinking about a future service contract, retries, and transaction state.

The current screen only validates values in the browser and displays a local accepted state. No money moves. Treating that distinction clearly is part of the design: the next version should get its authority from a service, not from a number the browser can change.

## Relationship to Swaragam

This is part of the broader Swaragam product exploration, but it is kept in a separate repository from the audio-analysis code. The separation lets the research pipeline remain focused while the payment boundary is still being worked out.

The intended connection is a future hosted path, not an existing integration:

```text
Swaragam experience -> application API -> payment provider
                           ^
             this repository is exploring the user-facing flow
```

The API, provider adapter, transaction store, and authenticated account flow are not implemented. [`docs/swaragam-integration.md`](docs/swaragam-integration.md) records a proposed seam and the questions that need answers before those pieces are built.

## What is here today

- A static local invoice-request screen with required-field, format, amount-range, and decimal-precision checks.
- Clear error and accepted states, including `aria-invalid` updates and a recoverable validation path.
- C# Playwright tests using NUnit, accessible labels, and a small Page Object.
- Nine behavior requirements linked to thirteen parameterized UI scenarios.
- A test strategy and a defect template designed to capture reproducible failures.

The minimum amount is `0.01`; the maximum is `100000.00`; both ends are inclusive. These values describe this demo only. They are not yet product or API requirements for Swaragam.

## What I am thinking through next

The interesting work begins at the boundary between a screen and a payment service. Some questions are still open:

- Should the browser request a priced plan or product ID instead of submitting an amount?
- How should retries avoid creating duplicate payment attempts?
- Which states should the UI show while a provider is waiting for confirmation?
- How should a provider callback be authenticated and reconciled with the user's view?
- What should be retained for support, and what data should never be collected here?

These are design questions, not implemented features. The next useful step is to settle the product and transaction model, then write an API contract and test it against a fake provider before connecting any real payment service.

## How the UI checks are organized

The case matrix in [`docs/test-cases.md`](docs/test-cases.md) states the behavior. `PaymentWorkflowTests` exercises the local page. `PaymentFormPage` keeps browser actions and accessible locators together. This makes it possible to read a scenario from expected behavior through to the assertion without hiding the interaction in setup code.

As a structural reference, I reviewed [hippo-digital/playwright-specflow-pom-dotnet](https://github.com/hippo-digital/playwright-specflow-pom-dotnet), which separates scenarios from page interactions in a C# Playwright suite. It uses SpecFlow; this project uses NUnit.

## Current state

The UI, scenario matrix, and supporting notes are drafted and reviewed. **The test suite has not yet been executed**, so there are no passing results to report. The documented commands below are the intended first run; after running them, record the revision, browser version, and actual counts in the execution record.

This project currently has no REST API tests, SQL or persistence checks, authentication, continuous-integration workflow, server-side validation, or payment processing. The demo uses synthetic values only.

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

[Swaragam](https://github.com/Ramki-2010/Swaragam) explores interpretable raga identification; [JARVIS](https://github.com/Ramki-2010/JARVIS) explores a local-first personal automation layer. This repository is a smaller product-systems question alongside them: how to make an external transaction boundary explicit, testable, and safe to evolve.

## License

MIT. See [`LICENSE`](LICENSE).

