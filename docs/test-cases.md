# Browser behavior map

This matrix tracks the behavior of the bundled invoice-request screen. Each row connects an input rule to a visible outcome and the NUnit method that exercises it. Service-side rules will be defined with the future API contract.

| Req ID | Behavior | Case ID | Input | Expected result | NUnit coverage | Status |
|---|---|---|---|---|---|---|
| WF-01 | Accept a well-formed request | UI-001 | `INV-1001`, `125.50` | Accepted state shows the invoice reference and two-decimal amount | `ValidInvoiceAndAmount_ShowsValidatedRequest` | Passed |
| WF-02 | Require an invoice reference | UI-002 | Blank or whitespace reference; valid amount | Field-specific error; no accepted state | `InvalidInvoiceReference_ShowsErrorWithoutAcceptedState` | Passed |
| WF-03 | Reject unsupported invoice characters | UI-003 | `INV_#7`; valid amount | Format error; no accepted state | `InvalidInvoiceReference_ShowsErrorWithoutAcceptedState` | Passed |
| WF-04 | Enforce the lower amount limit | UI-004 | `0.00`, `-1.00`, `0.001` | Minimum error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |
| WF-05 | Enforce decimal precision | UI-005 | `1.001` | Precision error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |
| WF-06 | Enforce the upper amount limit | UI-006 | `100000.01` | Maximum error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |
| WF-07 | Recover from a correctable error | UI-007 | Submit `0.00`, then `25.00` | Old error clears and the corrected request is accepted | `CorrectingInvalidAmount_ClearsErrorAndShowsAcceptedState` | Passed |
| WF-08 | Accept both inclusive amount limits | UI-008 | `0.01`, `100000.00` | Both values reach the accepted state with two decimals | `AmountAtSupportedBoundary_IsAccepted` | Passed |
| WF-09 | Require an amount | UI-009 | Blank amount; valid invoice reference | Amount error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |

## Latest execution record

- **Date:** 2026-12-15
- **Revision tested:** `ae0c7ea3aa5b97f75a4729d0ea31c4e41388dfee`
- **Environment:** GitHub Actions hosted Windows runner, .NET 8, Playwright Chromium
- **Build:** passed
- **Command:** `dotnet test .\\TransactionWorkflow.sln --configuration Release --no-build --logger "trx;LogFileName=ui-tests.trx"`
- **Result:** 21 passed, 0 failed, 0 skipped; workflow completed successfully
- **CI run:** https://github.com/Ramki-2010/transaction-workflow-validation/actions/runs/49610673606

## Previous execution record

- **Date:** 2026-12-12
- **Revision tested:** `986d868b2aad81e66703236ebcab7c72b16bc5a6`
- **Environment:** Windows 11 Home x64, .NET SDK 8.0.428, Playwright Chromium 159.0.8154.6
- **Build:** succeeded; 0 warnings, 0 errors
- **Command:** `dotnet test .\\TransactionWorkflow.sln --no-build --logger "console;verbosity=normal"`
- **Result:** 13 passed, 0 failed, 0 skipped; 2.03 seconds


- **Date:** 2026-12-12
- **Revision tested:** `986d868b2aad81e66703236ebcab7c72b16bc5a6`
- **Environment:** Windows 11 Home x64, .NET SDK 8.0.428, Playwright Chromium 159.0.8154.6
- **Build:** succeeded; 0 warnings, 0 errors
- **Command:** `dotnet test .\TransactionWorkflow.sln --no-build --logger "console;verbosity=normal"`
- **Result:** 13 passed, 0 failed, 0 skipped; 2.03 seconds

