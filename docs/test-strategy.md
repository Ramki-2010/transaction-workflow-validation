# Test strategy

## Intent

The current prototype stops at the browser. I want to know that the rules visible on this screen behave consistently before using them to shape an API contract. A useful failure should tell me which input rule broke, what the user saw, and whether the page recovered after correction.

## Risks this suite can examine

| Priority | Risk | Current check |
|---|---|---|
| High | An invalid invoice reference or amount reaches the accepted state | Required fields, malformed reference, amount range and precision; rejected cases assert no accepted state |
| High | A valid request is rejected or displayed inconsistently | Valid sample and both inclusive amount limits; two-decimal display |
| Medium | An error remains after the user fixes the input | Correct an invalid amount, then check the alert and accepted state |
| Out of scope | Duplicate charges, provider callbacks, persistence, authentication, or authorization | No API, provider, database, or identity layer exists in this prototype |

## Model and assumptions

- Tests open the checked-in `demo/index.html`; they do not call a network service.
- The demo accepts invoice references of 3–20 letters, digits, or hyphens.
- The demo amount range is `0.01` to `100000.00`, inclusive, with up to two decimal places.
- Amounts are displayed as USD for the exercise. There is no conversion, billing policy, or transaction settlement.
- All test inputs are synthetic.

Those limits keep the current UI deterministic. They should not be copied into a future API or product spec until pricing, currency, account, and provider rules are decided.

## Test design

- Open a fresh local page for each case so state does not leak between scenarios.
- Find controls by their accessible labels and the action by its role and name.
- For rejected input, assert the specific message, the invalid state, and the absence of an accepted state.
- For recovery, verify the prior error clears and the accepted state reflects the corrected input.
- Keep the requirement-to-case mapping in [`test-cases.md`](test-cases.md).

## Useful next test layer

Once a service contract exists, add API-level checks for server-owned pricing, idempotency, authentication, and transaction-state transitions. A fake provider should make decline, timeout, retry, and delayed confirmation deterministic. Those tests are future work; this suite does not cover them.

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

## Exit criteria and present status

Call this suite verified only after running the commands, recording the actual environment and counts, and documenting open defects. The code and case matrix have been reviewed, but **no test run is recorded yet**.
