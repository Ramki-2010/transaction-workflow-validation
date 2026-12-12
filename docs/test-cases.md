# Requirements and Test Cases

These requirements apply only to the bundled local demo; they do not describe a production payment or healthcare system.

| Req ID | Requirement | Case ID | Scenario / input | Expected result | NUnit coverage | Status |
|---|---|---|---|---|---|---|
| WF-01 | A valid invoice reference and amount are accepted | UI-001 | `INV-1001`, `125.50` | Confirmation names the invoice and formats the amount to two decimals | `ValidInvoiceAndAmount_ShowConfirmation` | Drafted; not run |
| WF-02 | Invoice reference is required | UI-002 | Blank or whitespace reference; positive amount | Error requests an invoice reference; no confirmation appears | `InvalidInvoiceReference_ShowsValidationAndNoConfirmation` | Drafted; not run |
| WF-03 | Invoice reference follows the allowed format | UI-003 | `INV_#7`; positive amount | Format error; no confirmation appears | `InvalidInvoiceReference_ShowsValidationAndNoConfirmation` | Drafted; not run |
| WF-04 | Amount is at least `0.01` | UI-004 | `0.00`, `-1.00`, `0.001` | Minimum amount error; no confirmation appears | `InvalidAmount_ShowsValidationAndNoConfirmation` | Drafted; not run |
| WF-05 | Amount has at most two decimal places | UI-005 | `1.001` | Precision error; no confirmation appears | `InvalidAmount_ShowsValidationAndNoConfirmation` | Drafted; not run |
| WF-06 | Amount does not exceed `100000.00` | UI-006 | `100000.01` | Maximum amount error; no confirmation appears | `InvalidAmount_ShowsValidationAndNoConfirmation` | Drafted; not run |
| WF-07 | A user can correct an invalid amount | UI-007 | Submit zero, then submit `25.00` | Prior error clears and success confirmation appears | `CorrectingInvalidAmount_ClearsErrorAndShowsConfirmation` | Drafted; not run |
| WF-08 | Inclusive amount limits are accepted | UI-008 | `0.01` and `100000.00` | Both values produce a confirmation formatted to two decimals | `AmountAtSupportedBoundary_IsAccepted` | Drafted; not run |
| WF-09 | Amount is required | UI-009 | Blank amount with valid invoice reference | Valid amount error; no confirmation appears | `InvalidAmount_ShowsValidationAndNoConfirmation` | Drafted; not run |

## Execution record

No executions are recorded. After a real run, record revision, date, operating system, browser version, command, pass/fail counts, and defect IDs here. Do not infer a passing result from source review.
