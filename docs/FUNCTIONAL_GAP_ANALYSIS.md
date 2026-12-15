# Functional Gap Analysis

## Scope and evidence

This assessment is for the currently open `mandai_app` workspace. It contains
a Flutter client and an ASP.NET Core 10 ADO.NET API; it is not the requested
ASP.NET Web Forms/.NET Framework 4.8 application. Per the selected scope, the
local `mandai_1` checkout was inspected read-only and remains unchanged. No
GitHub push or commit was made.

Evidence includes the Web Forms project inventory, its README/deployment
instructions, the checked-in SQL schema and migration scripts, the existing
workspace analysis documents, and the current Flutter/API source. A source
implementation is not considered functionally verified unless an end-to-end
test is recorded in [WORKFLOW_TEST_REPORT.md](./WORKFLOW_TEST_REPORT.md).

## Workflow classification

| Workflow | Source status | Verified status | Evidence / gap |
|---|---|---|---|
| Sign-in and session | Implemented in both source systems | Needs verification | Web Forms OTP/Forms Authentication and mobile OTP/JWT flows exist. Live ACL delivery is unavailable; invalid OTP/rate-limit and session-expiry workflows were not fully exercised. |
| Employee and market management | Partial | Needs verification | Web Forms supports employee and market maintenance, but assignment history/transfer and role-permission editing are not present in the inspected Masters UI. Mobile API master endpoints are read-only. |
| Customer and property | Implemented in receipt/search paths | Partial | Customer/property search and receipt history exist. Property uniqueness is constrained by market and number in the reference schema; multi-property/reuse behavior needs integration tests. |
| OTA/Gale receipts | Implemented | Needs verification | Server-side amount calculation, receipt sequencing and cash receipt creation exist. Full receipt lifecycle has not been tested against an approved test database. |
| Pheri Parvana | Partial | Needs verification | Separate receipt fields and restricted-account checks exist. Renewal/subsequent-application rules and live PDF/SMS behavior require business-owner and test-database confirmation. |
| Cash payment | Implemented | Needs verification | Cash receipts are created server-side; no controlled end-to-end receipt was created during this task. |
| Razorpay payment | Partial | Needs verification | Order creation, signature checks and captured-payment verification exist. There is no webhook/reconciliation worker. API finalization was made transactional in this change, but no provider test transaction was run. |
| Receipt listing/details/void/delete | Implemented in source | Needs verification | Search, detail, void and soft-delete flows exist. Authorization, mandatory reason/reversal handling and audit history need role-based integration tests. |
| PDF and SMS | Partial | Needs verification | ACL/PDF proxy and resend paths exist. The documented local database lacks `ReceiptDownloadTokens` and `ReceiptSmsNotifications`; ACL HTTPS timed out in prior verification. |
| Dashboard and reports | Partial | Needs verification | Live SQL-backed dashboard and collection/GST summaries exist. Separate failed/pending/voided-payment and reconciliation reporting are absent or unverified. |
| Audit history | Implemented in source | Needs verification | Audit access is role-restricted and SQL schema includes append-only protection. Direct-URL authorization and event coverage require tests. |
| Master configuration | Partial | Needs verification | Legacy UI contains market, receipt type, GST/fee and employee maintenance. Assignment and role/permission workflows are missing. Mobile API master operations are read-only. |
| Marathi/English | Partial | Needs verification | Mobile language selection and localization infrastructure exist, but several labels/messages remain untranslated. |

## Confirmed defects and dependencies

1. **Razorpay finalization atomicity (fixed in the current API).** The previous
   flow committed receipt/payment rows before updating the pending order in a
   separate transaction. A failure at that boundary could leave a paid receipt
   with an order marked `Failed`. The receipt, payment, and completed-order
   update now share one SQL transaction; a failed transaction rolls back the
   claim and receipt together.
2. **Assignment schema compatibility (migration prepared, not run).** The
   reference schema's initial `EmployeeMarketAssignment` definition omits
   `IsActive` and `IsPrimary`, but a later section of the full schema script
   adds them. Existing databases that stopped at the earlier definition will
   fail current API assignment queries. An additive migration is available at
   `database/migrations/20261215_mobile_api_support.sql`.
3. **PDF/SMS support tables (migration prepared, not run).** Earlier
   read-only inspection recorded `ReceiptDownloadTokens` and
   `ReceiptSmsNotifications` missing from the selected local database. The
   migration creates these tables only when absent and adds the existing
   `Receipt.SmsResend` permission without duplicating grants.
4. **No payment webhook/reconciliation.** Captured payments that do not
   complete the client verification request still need an operator/recovery
   path. This requires a defined reconciliation policy and test credentials.
5. **No live integration tests.** SQL writes, Razorpay test-mode payments, ACL
   SMS, PDF delivery, and production IIS behavior have not been verified.

## Not changed

The legacy Web Forms checkout was not modified. No production database was
altered, no external credentials were added, and no workflow was represented
as live-tested without evidence. See [IMPLEMENTATION_TRACKER.md](./IMPLEMENTATION_TRACKER.md)
for prioritized remaining work.
