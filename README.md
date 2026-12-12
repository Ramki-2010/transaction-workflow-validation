# Transaction Workflow Validation

A small, local payment-form demo with a C# Playwright UI test suite. This project is a hands-on portfolio project for practicing how to turn workflow requirements into readable, repeatable UI checks.

**Repository:** [Ramki-2010/transaction-workflow-validation](https://github.com/Ramki-2010/transaction-workflow-validation)  
**Status:** Work in progress. The code and test cases are drafted and reviewed; tests have not yet been run.

## Why this project

I wanted a focused way to practice UI automation around a transaction-style workflow: entering details, validating input, submitting, and recovering from errors. A local demo keeps the exercise reproducible and avoids depending on real payment services or personal data. The scenarios and supporting documents are meant to make the testing decisions easy to review and extend.

This is a learning project. It is not a production payment system and does not represent healthcare or payment-provider integration.

## Design reference

The structure was informed by reviewing [hippo-digital/playwright-specflow-pom-dotnet](https://github.com/hippo-digital/playwright-specflow-pom-dotnet), an existing C# Playwright example. I used its separation of scenarios from page interactions as a reference when organizing the test cases and `PaymentFormPage`. That project uses SpecFlow; this one uses NUnit. This reference was reviewed while developing this project; it is not a claim of earlier project history or direct derivation.

## What is implemented

- A static HTML payment-form demo with input validation, accessible error states, and a submission confirmation.
- A C# Playwright page object that centralizes field locators and user actions.
- NUnit UI scenarios for the main workflow, invalid inputs, amount boundaries, and recovery after errors.
- A test-case matrix mapping nine workflow requirements to thirteen parameterized scenarios.
- A test strategy and GitHub issue template for documenting defects consistently.
- A review pass that aligned validation behavior, error messages, and `aria-invalid` state checks.

See [`docs/test-cases.md`](docs/test-cases.md) for requirement-to-test mapping and [`docs/test-strategy.md`](docs/test-strategy.md) for scope, risks, and execution criteria.

## Current status and next steps

The project files are prepared for review. The test suite has **not** been executed, so there are no passing test results to report. Next steps are to restore dependencies, install the Playwright browser, run the suite, fix any failures, and record the actual results.

This repository currently covers browser UI behavior only. It has no REST API tests, database or SQL checks, authentication, CI workflow, server-side validation, or real transaction processing. The demo stores and transmits no payment data.

## Repository layout

```text
TransactionWorkflow.sln
.editorconfig
.gitignore
LICENSE
README.md
.github/ISSUE_TEMPLATE/bug_report.md
docs/
  test-cases.md
  test-strategy.md
tests/TransactionWorkflow.UiTests/
  Pages/PaymentFormPage.cs
  demo/index.html
  PaymentWorkflowTests.cs
  TransactionWorkflow.UiTests.csproj
```

## Requirements

- .NET 8 SDK
- NuGet access to restore packages
- PowerShell (`pwsh`) for Playwright browser installation

## Build and run

From the repository root:

```powershell
dotnet restore .\TransactionWorkflow.sln
dotnet build .\TransactionWorkflow.sln --no-restore
pwsh .\tests\TransactionWorkflow.UiTests\bin\Debug\net8.0\playwright.ps1 install chromium
dotnet test .\TransactionWorkflow.sln --no-build
```

These are the intended commands; they have not yet been run for this project. See [Microsoft's Playwright for .NET documentation](https://playwright.dev/dotnet/docs/intro) for framework setup details.

## AI-assisted development

AI coding assistance was used during drafting and review. The implementation and test results still require owner review and execution; no test pass or production-readiness claim is made.

## License

MIT. See [`LICENSE`](LICENSE).


