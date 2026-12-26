# Browser behavior map

This matrix tracks the behavior of the bundled invoice-request screen. Each row connects an input rule to a visible outcome and the NUnit test that exercises it. Service-side rules will be defined with the future API contract.

| Req ID | Behavior | Case ID | Input | Expected result | NUnit coverage | Status |
|---|---|---|---|---|---|---|
| WF-01 | Accept a well-formed request | UI-001 | `INV-1001`, `125.50` | Accepted state shows the invoice reference and two-decimal amount | `ValidInvoiceAndAmount_ShowsValidatedRequest` | Passed |
| WF-02 | Require an invoice reference | UI-002 | Blank or whitespace reference; valid amount | Field-specific error; no accepted state | `InvalidInvoiceReference_ShowsErrorWithoutAcceptedState` | Passed |
| WF-03 | Reject unsupported invoice characters | UI-003 | `INV_#7`; valid amount | Format error; no accepted state | `InvalidInvoiceReference_ShowsErrorWithoutAcceptedState` | Passed |
| WF-04 | Enforce the lower amount limit | UI-004 | `0.00`, `-1.00`, `0.001` | Minimum error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |
| WF-05 | Enforce decimal precision | UI-005 | `1.001` | Precision error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |
| WF-06 | Enforce the upper amount limit | UI-006 | `100000.01` | Maximum error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |
| WF-07 | Recover from a correctable amount error | UI-007 | Submit `0.00`, then `25.00` | Old error clears and the corrected request is accepted | `CorrectingInvalidAmount_ClearsErrorAndShowsAcceptedState` | Passed |
| WF-08 | Accept both inclusive amount limits | UI-008 | `0.01`, `100000.00` | Both values reach the accepted state with two decimals | `AmountAtSupportedBoundary_IsAccepted` | Passed |
| WF-09 | Require an amount | UI-009 | Blank amount; valid invoice reference | Amount error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Passed |
| WF-10 | Reject invoice references outside the length range | UI-010 | 2-character and 21-character references | Format error; no accepted state | `InvoiceReferenceOutsideLengthBounds_IsRejected` | Passed |
| WF-11 | Accept invoice references at both length limits | UI-011 | 3-character and 20-character references | Accepted state includes the reference | `InvoiceReferenceAtLengthBounds_IsAccepted` | Passed |
| WF-12 | Normalize one decimal place for display | UI-012 | `0.1`, `1.2` | Accepted state displays `$0.10` and `$1.20` | `AmountWithOneDecimal_IsDisplayedWithTwo` | Passed |
| WF-13 | Submit from the keyboard | UI-013 | Valid request; press Enter from amount field | Request reaches accepted state | `PressingEnter_SubmitsValidRequest` | Passed |
| WF-14 | Recover from an invalid invoice reference | UI-014 | Submit invalid reference, then valid reference | Error clears and corrected request is accepted | `CorrectingInvalidInvoice_ClearsErrorAndShowsAcceptedState` | Passed |
| WF-15 | Focus the field that needs correction | UI-015 | Invalid invoice and invalid amount submissions | Focus moves to the invalid input | `ValidationError_FocusesInvalidField` | Passed |
| WF-16 | Trim surrounding invoice-reference spaces | UI-016 | ` INV-1008 ` | Accepted state shows the trimmed reference | `ValidInvoiceWithOuterSpaces_UsesTrimmedReference` | Passed |
| WF-17 | Clear accepted state after an invalid resubmission | UI-017 | Submit valid request, then invalid amount | Old accepted state clears and validation error appears | `InvalidResubmission_ClearsPreviousAcceptedState` | Passed |

## Purchase-service contract checks

The NUnit contract suite exercises the application service with an in-memory store and fake provider. It checks that catalog pricing is authoritative, repeated requests reuse a checkout, unknown products are rejected before provider calls, an idempotency key cannot be reused for another product under the same account, and a reserved purchase can retry after a simulated provider failure.

These tests do not exercise an HTTP endpoint, database, authentication middleware, provider SDK, or webhook.

## Latest execution record

- **Date:** 2026-12-26
- **Revision tested:** `6e54ec88943bc4a5336dac8a4f285a6eb545ad50`
- **Environment:** GitHub Actions hosted Windows runner, .NET 8, Playwright Chromium
- **Build:** passed
- **Command:** `dotnet test .\\TransactionWorkflow.sln --configuration Release --no-build --logger "trx;LogFileName=ui-tests.trx"`
- **Result:** 30 passed, 0 failed, 0 skipped (25 UI cases and 5 purchase-service contract tests)
- **CI run:** https://github.com/Ramki-2010/transaction-workflow-validation/actions/runs/51992290999

## Previous execution record

- **Date:** 2026-12-15
- **Revision tested:** `ae0c7ea3aa5b97f75a4729d0ea31c4e41388dfee`
- **Environment:** GitHub Actions hosted Windows runner, .NET 8, Playwright Chromium
- **Build:** passed
- **Result:** 21 passed, 0 failed, 0 skipped
- **CI run:** https://github.com/Ramki-2010/transaction-workflow-validation/actions/runs/49610673606

## Earlier execution record

- **Date:** 2026-12-12
- **Revision tested:** `986d868b2aad81e66703236ebcab7c72b16bc5a6`
- **Environment:** Windows 11 Home x64, .NET SDK 8.0.428, Playwright Chromium 159.0.8154.6
- **Build:** succeeded; 0 warnings, 0 errors
- **Command:** `dotnet test .\\TransactionWorkflow.sln --no-build --logger "console;verbosity=normal"`
- **Result:** 13 passed, 0 failed, 0 skipped; 2.03 seconds
