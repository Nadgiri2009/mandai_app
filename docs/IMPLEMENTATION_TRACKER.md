# Implementation Tracker

Priorities: **P0** financial integrity/security; **P1** core workflows and
schema compatibility; **P2** reporting, administration and usability.

| ID | Priority | Item | Status | Owner/dependency |
|---|---|---|---|---|
| PAY-01 | P0 | Commit the receipt/payment and pending Razorpay order state atomically | Done in current API | Build/test passed; live DB/provider test remains open |
| DB-01 | P0 | Make existing `EmployeeMarketAssignment` schema compatible with API queries without losing assignments | Migration authored; not applied | Apply only after confirming target DB and approval |
| DB-02 | P1 | Add missing PDF-token, SMS-notification and pending-payment support tables idempotently | Migration authored; not applied | Validate against a backed-up development/test database |
| PAY-02 | P0 | Add pending/captured-payment reconciliation and safe operator recovery | Open | Requires approved recovery rules and Razorpay test credentials |
| AUTH-01 | P0 | Verify OTP invalid/expired/rate-limit and role/session restrictions end to end | Open | ACL access and test-account environment |
| SMS-01 | P1 | Verify ACL delivery, delivery status, retry/resend and duplicate-notification behavior | Blocked | ACL outbound HTTPS currently times out; approved template/credentials required |
| RCPT-01 | P1 | Exercise OTA, Gale, Pheri, customer/property reuse, duplicate prevention, void and soft delete | Open | Approved database backup/test clone required |
| PDF-01 | P1 | Verify PDF accuracy, authorization, download tokens and printing | Blocked | Apply schema migration in test DB and configure legacy PDF service |
| MAST-01 | P1 | Implement authorized employee/market assignment and master mutations in the mobile API | Open | Verify source behavior and transaction/audit requirements first |
| RPT-01 | P2 | Add missing payment-state/reconciliation reporting where the business rules support it | Open | Confirm report definitions with system owner |
| L10N-01 | P2 | Complete Marathi and English coverage | Open | Localization review |
| WEB-01 | P1 | Build and test the original Web Forms application | Not run | Outside the selected writable workspace; legacy checkout remains read-only |
| IOS-01 | P2 | Verify iOS build and device workflows | Blocked | Requires macOS and Xcode |

The current change intentionally does not invent a webhook recovery policy,
apply a database migration, or expand the mobile master-data API without
verified authorization and audit semantics.
