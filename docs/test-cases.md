# Browser behavior map

This matrix is the working contract for the bundled local page. Each row describes one behavior to observe, the data used to exercise it, and the NUnit method that checks it. These are demo rules, not approved requirements for a production Swaragam payment service.

| Req ID | Behavior | Case ID | Input | Expected result | NUnit coverage | Status |
|---|---|---|---|---|---|---|
| WF-01 | Accept a well-formed request | UI-001 | `INV-1001`, `125.50` | Accepted state shows the invoice reference and two-decimal amount | `ValidInvoiceAndAmount_ShowsValidatedRequest` | Draft; not run |
| WF-02 | Require an invoice reference | UI-002 | Blank or whitespace reference; valid amount | Field-specific error; no accepted state | `InvalidInvoiceReference_ShowsErrorWithoutAcceptedState` | Draft; not run |
| WF-03 | Reject unsupported invoice characters | UI-003 | `INV_#7`; valid amount | Format error; no accepted state | `InvalidInvoiceReference_ShowsErrorWithoutAcceptedState` | Draft; not run |
| WF-04 | Enforce the lower amount limit | UI-004 | `0.00`, `-1.00`, `0.001` | Minimum error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Draft; not run |
| WF-05 | Enforce decimal precision | UI-005 | `1.001` | Precision error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Draft; not run |
| WF-06 | Enforce the upper amount limit | UI-006 | `100000.01` | Maximum error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Draft; not run |
| WF-07 | Recover from a correctable error | UI-007 | Submit `0.00`, then `25.00` | Old error clears and the corrected request is accepted | `CorrectingInvalidAmount_ClearsErrorAndShowsAcceptedState` | Draft; not run |
| WF-08 | Accept both inclusive amount limits | UI-008 | `0.01`, `100000.00` | Both values reach the accepted state with two decimals | `AmountAtSupportedBoundary_IsAccepted` | Draft; not run |
| WF-09 | Require an amount | UI-009 | Blank amount; valid invoice reference | Amount error; no accepted state | `InvalidAmount_ShowsErrorWithoutAcceptedState` | Draft; not run |

## Execution record

No test execution is recorded yet. After the first real run, add the source revision, date, operating system, browser version, command, pass/fail counts, and any defect IDs. Source review is not a substitute for execution.

