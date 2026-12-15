# Mobile Workflow Completion

**Reviewed:** 2026-12-15  
**Scope:** compare the current Flutter/API implementation with the read-only
Mandai Web Forms reference; make confirmed receipt corrections without
rebuilding the app.

## Completed in this change

- OTA/Gale quote fields load in the form immediately after market and type
  selection. The server supplies base, CGST, SGST, configured fee and total.
- Server quote refreshes when the base amount changes and when the user
  explicitly refreshes. Stale data is cleared on market/type changes.
- OTA/Gale identification is restored as a required field, matching the
  verified source. New OTA/Gale receipts use the entered property number
  instead of a generated placeholder.
- Pheri pricing falls back to the source's INR 4,100 base and INR 450 CGST /
  INR 450 SGST only when no fixed base exists. Configured fixed taxes and
  amount-override restrictions are enforced server-side.
- Pheri fields and amounts remain distinct from OTA/Gale fields. The server
  continues to authorize the restricted account on quote/create/payment/read
  paths; hiding a menu option is not the security boundary.
- Cash and Razorpay order creation both require the OTA/Gale property number
  and independently recalculate the amount on the server.
- Focused Flutter widget tests and API pricing/request tests were added.

## Existing capabilities retained

The target already contains OTP/session management, dashboard summaries,
markets, customer search/details/history, receipt list/detail, cash and
Razorpay payment paths, PDF/share/OS printing, receipt void/soft-delete,
reports, audit logs, SMS resend, profile and English/Marathi locale resources.
API access uses parameterized ADO.NET against the existing SQL Server; there
is no direct database connection from Flutter.

## Confirmed gaps not completed here

- Master management is incomplete: the API master endpoints are read-only and
  the Flutter app has no market, employee, role/permission, GST, receipt-type,
  business-type or fee administration screens.
- Receipt creation does not yet send an automatic ACL SMS; authorized SMS
  resend exists. SMS delivery failure behavior for a newly issued receipt
  needs an integration test and should not undo payment.
- There is no payment reconciliation worker or verified business rule for
  pending/cancelled payment recovery.
- Dedicated Bluetooth thermal printing is absent. Current print uses the
  platform printing flow.
- Marathi localization is partial; several screens still contain hardcoded
  English labels. Built-in PDF fonts may not render Marathi correctly.
- No source-backed renewal workflow was found for Pheri Parvana.
- Live ACL/Razorpay, receipt-write, schema-migration, iOS and physical-device
  verification remain outstanding.

## Files changed for the receipt correction

- `lib/features/receipts/presentation/receipt_create_screen.dart`
- `lib/features/receipts/presentation/receipt_amount_section.dart`
- `lib/features/receipts/data/receipt_repository.dart`
- `api/Mandai.Api/Controllers/ApiController.cs`
- `api/Mandai.Api/Controllers/PaymentsController.cs`
- `api/Mandai.Api/Models/Contracts.cs`
- `api/Mandai.Api/Services/ReceiptPricing.cs`
- `api/Mandai.Api.Tests/ReceiptPricingTests.cs`
- `test/features/receipts/receipt_amount_section_test.dart`

No reference-repository files, production schema, or provider credentials were
changed. See [the comparison](ORIGINAL_VS_MOBILE_GAP_ANALYSIS.md),
[OTA/Gale details](OTA_GALE_IMPLEMENTATION.md),
[Pheri authorization](PHERI_PARVANA_AUTHORIZATION.md), and
[verification results](MOBILE_TEST_REPORT.md).
