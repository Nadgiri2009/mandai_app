# Mobile Workflow Completion

**Reviewed:** 2026-12-15  
**Scope:** compare the current Flutter/API implementation with the read-only
Mandai Web Forms reference; make confirmed receipt corrections without
rebuilding the app.

## Completed in this change

- OTA/Gale quote fields load in the form immediately after market and type
  selection. The server supplies base, CGST, SGST, configured fee and total.
- Manual OTA/Gale base entry is limited to current active Admin/SuperAdmin
  roles verified by the API against SQL Server. With no fixed amount or active
  rate card, administrators receive an editable empty field and one
  informational message; employees remain read-only and cannot continue.
- The API uses fixed-base-first, then latest active market/type RateCard
  pricing and retrieves the current fee from configuration row 1. Cash and
  Razorpay creation independently validate the user-submitted base amount and
  calculate 9% CGST plus 9% SGST and the live fee server-side.
- Server quotes refresh when the base amount changes and when the user
  explicitly refreshes. Stale amounts and breakdowns clear on market/type
  changes; the responsive form is scrollable and keyboard-safe.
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
- Cash receipt and Razorpay order endpoints now enforce durable idempotency
  using a required per-user/per-operation request key and payload hash. The
  additive migration
  `database/migrations/20261215_receipt_request_idempotency.sql` has been
  created but not executed; it must be applied before deploying the API
  changes. An unresolved Razorpay order claim intentionally conflicts on
  retries to avoid creating a second provider order.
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
- `lib/core/network/api_exception.dart`
- `lib/l10n/app_en.arb`
- `lib/l10n/app_mr.arb`
- `lib/l10n/generated/app_localizations.dart`
- `lib/l10n/generated/app_localizations_en.dart`
- `lib/l10n/generated/app_localizations_mr.dart`
- `api/Mandai.Api/Controllers/ApiController.cs`
- `api/Mandai.Api/Controllers/PaymentsController.cs`
- `api/Mandai.Api/Models/Contracts.cs`
- `api/Mandai.Api/Program.cs`
- `api/Mandai.Api/Services/AccessService.cs`
- `api/Mandai.Api/Services/OtaGalePricingService.cs`
- `api/Mandai.Api/Services/ReceiptPricing.cs`
- `api/Mandai.Api.Tests/ReceiptPricingTests.cs`
- `test/features/receipts/receipt_amount_section_test.dart`
- `test/features/receipts/receipt_create_screen_test.dart`
- `docs/OTA_GALE_PRICING_GAP_REPORT.md`
- `docs/OTA_GALE_IMPLEMENTATION.md`
- `docs/ORIGINAL_VS_MOBILE_GAP_ANALYSIS.md`
- `docs/MOBILE_WORKFLOW_COMPLETION.md`
- `docs/MOBILE_TEST_REPORT.md`

No reference-repository files, production schema, or provider credentials were
changed. See [the comparison](ORIGINAL_VS_MOBILE_GAP_ANALYSIS.md),
[OTA/Gale details](OTA_GALE_IMPLEMENTATION.md),
[Pheri authorization](PHERI_PARVANA_AUTHORIZATION.md), and
[verification results](MOBILE_TEST_REPORT.md).
