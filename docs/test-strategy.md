# Test strategy

## Intent

The current prototype stops at the browser. I want to know that the rules visible on this screen behave consistently before using them to shape an API contract. A useful failure should point to the input rule, the message a person saw, and whether the page recovered after correction.

## Risks this suite can examine

| Priority | Risk | Current check |
|---|---|---|
| High | An invalid invoice reference or amount reaches the accepted state | Required fields, malformed reference, amount range and precision; rejected cases assert no accepted state |
| High | A valid request is rejected or displayed inconsistently | Valid sample and both inclusive amount limits; two-decimal display |
| Medium | An error remains after the user fixes the input | Correct an invalid amount, then check the alert and accepted state |
| Next layer | Duplicate charges, provider callbacks, persistence, authentication, authorization | Cover these with service and contract tests once the API is defined |

## Model and assumptions

- Tests run directly against the checked-in local `demo/index.html`.
- The demo accepts invoice references of 3–20 letters, digits, or hyphens.
- The demo amount range is `0.01` to `100000.00`, inclusive, with up to two decimal places.
- Amounts display as USD in this exercise; conversion and billing policy belong to the service design.
- All test inputs are synthetic.

These limits keep the current UI deterministic. Define production limits with pricing, currency, account, and provider rules in the API contract.

## Test design

- Open a fresh local page for each case so state does not leak between scenarios.
- Find controls by their accessible labels and the action by its role and name.
- For rejected input, assert the specific message, the invalid state, and the absence of an accepted state.
- For recovery, verify the prior error clears and the accepted state reflects the corrected input.
- Keep the requirement-to-case mapping in [`test-cases.md`](test-cases.md).

## Useful next test layer

Once a service contract exists, add API-level checks for server-owned pricing, idempotency, authentication, and transaction-state transitions. A fake provider should make decline, timeout, retry, and delayed confirmation deterministic. These checks belong to the next layer of the project.

## Environment and run

The suite targets .NET 8 and the package versions pinned in the project file. Playwright runs Chromium against the copied local page. From the repository root:

```powershell
dotnet restore .\TransactionWorkflow.sln
dotnet build .\TransactionWorkflow.sln --no-restore
pwsh .\tests\TransactionWorkflow.UiTests\bin\Debug\net8.0\playwright.ps1 install chromium
dotnet test .\TransactionWorkflow.sln --no-build
```

## Defects and evidence

For a defect, capture the case ID, revision, operating system and browser, preconditions, exact steps, expected and actual behavior, severity, and reproducibility. Remove personal or financial data from screenshots and logs. The repository issue template follows this format.

## Execution record

The suite was run on 2026-12-12 against revision `986d868b2aad81e66703236ebcab7c72b16bc5a6` on Windows 11 Home x64, .NET SDK 8.0.428, and Playwright Chromium 159.0.8154.6. Build succeeded with 0 warnings and 0 errors; 13 UI cases passed, 0 failed, and 0 were skipped. See [`test-cases.md`](test-cases.md) for the command and full run record.


