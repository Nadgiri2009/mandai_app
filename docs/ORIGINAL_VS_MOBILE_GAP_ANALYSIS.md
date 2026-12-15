# Original vs Mobile Gap Analysis

**Reviewed:** 2026-12-15  
**Source of truth:** local read-only checkout of `mandai_1`  
**Target:** this `mandai_app` workspace

The reference Web Forms project was inspected without modification. It contains
the business workflows and SQL access but no mobile HTTP API. The mobile app
uses the target workspace's ASP.NET Core API and the existing SQL Server
schema; Flutter does not connect to SQL Server directly.

## Module comparison

| Module | Original system | Mobile implementation | Finding |
|---|---|---|---|
| Authentication and permissions | Registered users, role and market assignments, session checks, special Pheri identity check | OTP request/verify, refresh/logout, secure token storage, permissions and market assignments from the API | Implemented for mobile; real ACL OTP delivery and production authentication were not exercised in this audit. Development OTP is loopback-only. |
| Dashboard | Role-scoped collection figures and receipt summaries | Server-backed daily/monthly, cash/online and market/employee summaries | Implemented; live role scopes were not integration-tested here. |
| OTA/Gale receipts | Select market/type, enter OTA/Gale number, use configured amount or market rate, calculate taxes and fee, take payment, issue receipt/PDF and send SMS | Quote, cash/Razorpay, list/details, PDF, void/delete and SMS resend endpoints/screens | Fixed-base-first and active market/type RateCard rules, current Admin/SuperAdmin manual entry, employee read-only handling and server-side 9%+9% GST/live-fee recalculation are implemented. Cash creation and Razorpay order creation now use per-user idempotency keys; the additive persistence migration must be applied before those API endpoints are deployed. Automatic SMS on initial issue is not yet integrated. |
| Pheri Parvana | Restricted account; applicant/address, business type, validity, particulars, fixed/default pricing, permit and receipt details | Restricted receipt type, applicant fields, quote, cash/Razorpay, permit creation, receipt/PDF | Authorization and source default pricing are server-checked. No separate renewal workflow was found in the inspected source; renewal semantics remain unimplemented/unverified. |
| Customers and properties | Customer matched by mobile; OTA/Gale property matched by market and identification number; property/receipt history | Customer search/details/history; receipt creation reuses customer by mobile and property by market/number | Implemented in core paths; no separate property-management screen or write API exists. |
| Payments | Cash and Razorpay, receipt finalization after successful verification | Server-priced Razorpay order, captured-payment verification, transactional receipt creation and duplicate-finalization guard | Core flows implemented. Provider transactions, payment cancellation recovery, and reconciliation were not tested; no reconciliation worker is present. |
| Receipts and audit | List/search/detail, PDF, void/delete controls and audit records | List/search/detail, PDF, SMS resend, SuperAdmin void/soft-delete, audit log | Implemented with API authorization; financial write paths were not tested against a disposable database. |
| Reports | Date-scoped daily, market and employee collection and GST summaries | Daily, monthly, date-wise, market, employee, cash, online, GST and parvana reports | Implemented through a server API. There is no distinct financial-year report workflow; date filtering can cover the financial year. |
| Masters and administration | Admin UI manages markets, receipt types, GST, OTA/Gale fee, employees and related masters | API exposes protected master reads; Flutter has no master-management feature and no master mutation endpoints | **Confirmed missing.** Requires verified CRUD rules, history/audit behavior and server endpoints before implementation. |
| SMS, PDF and printing | ACL receipt SMS, receipt PDF and print workflow | ACL resend endpoint, local PDF generation and OS print/share actions | Partial: automatic SMS on issue and dedicated Bluetooth thermal printing are not implemented. Built-in PDF fonts may not render Marathi reliably. |
| Marathi and English | Localized Web Forms labels/content | `en`/`mr` localization resources and locale selector | Partial: localization infrastructure exists, but many receipt/report strings remain hardcoded English. |
| Responsive devices | Browser-based application | Flutter responsive layouts for phone/tablet and Android/iOS targets | Android debug build is testable on this host; iOS build/device validation requires macOS/Xcode and was not run. |

## Access matrix

| Account/access | OTA/Gale | Pheri Parvana | Data scope |
|---|---:|---:|---|
| SuperAdmin | Yes | Only if the account also matches the original restricted identity | Broad administrative access in the API |
| Assigned Market Officer | Yes | No, unless the active identity matches the restricted account | Assigned markets and employee-scoped records |
| Designated Pheri account | Yes, as the source permits the general types | Yes | Still subject to active market assignment and API receipt scoping |

Pheri authorization is an identity check in the reference, not a general role
grant. Consequently, a SuperAdmin role alone does not bypass that check.

## Required follow-up

1. Implement admin master mutations only after documenting each source
   validation, role permission, audit record and effective-date rule.
2. Add and test the automatic receipt-SMS flow without making SMS delivery a
   prerequisite for a paid receipt.
3. Confirm payment reconciliation/cancellation recovery with the business and
   payment provider.
4. Complete Marathi coverage, a Marathi-capable PDF font path and Bluetooth
   printer requirements.
5. Add API integration tests against an approved disposable database and test
   Razorpay/ACL using approved provider test credentials.

See [OTA/Gale implementation](OTA_GALE_IMPLEMENTATION.md),
[Pheri authorization](PHERI_PARVANA_AUTHORIZATION.md),
[workflow status](MOBILE_WORKFLOW_COMPLETION.md), and
[test report](MOBILE_TEST_REPORT.md).
