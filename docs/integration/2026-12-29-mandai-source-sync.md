# Mandai source integration log — 2026-12-29

## Repository baseline

- Source: `Nadgiri2009/mandai_1`, branch `main`, commit
  `5be14e3e9c88b29712bd5aa9eac1484b36da8399`.
- Target: `Nadgiri2009/mandai_app`, branch `main`, starting commit
  `af225f446fc201314b6c9e3d3c6e4dfc0f15bf8b`.
- Target `main` was clean and matched `origin/main` before integration. A local
  safety branch, `backup/pre-source-integration-2026-12-29`, was created; it was
  not pushed.
- The source is an ASP.NET Web Forms/.NET Framework 4.8 application. The target
  is Flutter plus an ASP.NET Core API. Their application code is not a
  drop-in replacement.

## Comparison and integration

| Area | `mandai_1` source | Existing mobile target | Action and status |
|---|---|---|---|
| Authentication | Web Forms login, roles, and permissions | Mobile OTP, token session, and role-based routes | Kept both application paths separate; no OTP, SMS, or role behavior was replaced. |
| Dashboard and reports | Web Forms dashboard, reports, and audit screens | Existing Flutter dashboard and reporting routes | Added Web Forms implementation under `webforms/`; mobile routes remain unchanged. |
| Masters and properties | Market, receipt type, Peth, Zone, employee, Gale/Ota, and related management | Existing API-backed mobile master screens | Added source Web Forms screens and SQL scripts. No mobile-only master data was introduced. |
| Excel import | Market-2 import, preview, staging, and market mapping | No matching mobile import workflow | Included the source implementation and its SQL scripts. Workbooks remain administrator-provided runtime inputs and were not committed. |
| Receipt creation and pricing | Receipt-field configuration, settlement fields, PTN lookup, and Khulijaga/Market-2 pricing | Existing OTA/Gale and Pheri API/mobile workflows | Aligned API receipts and payments to the source tables; added PTN validation/autofill and partial-payment summaries in Flutter. Khulijaga mobile issuance remains blocked until its market mapping and prices are verified. |
| Payments and receipt verification | Source Web Forms payment/receipt verification paths | Existing mobile payment and receipt APIs | Kept the existing gateway integration and credentials; persisted receipt transactions in source `dbo.Payment`. No live payment was initiated. |
| Database | Source schema changes and supporting SQL scripts | Existing mobile API schema and migrations | Applied only the additive receipt-idempotency migration after verifying the SQL Server backup. No receipt/customer test records or Web Forms SQL scripts were applied. |
| Android/iOS UI | Web Forms layouts and validation | Flutter mobile screens | Kept the native Flutter architecture and existing mobile screens. |

Eighty-nine selected source files were added under `webforms/`: project and
application code, SQL scripts, relevant Markdown documentation, and two
architecture diagrams. Operational spreadsheets, receipt/export PDFs,
screenshots, sample artifacts, and Postman instruction files were excluded.
The root `README.md` and `.gitignore` were updated. The Web Forms project no
longer references excluded workbook files. Its `Web.config` disables debug
compilation and requires HTTPS for authentication cookies.

Current change inventory: 92 files added, 22 modified, and 0 deleted (114
changed files total). This includes the PTN lookup service, this log, the
refresh-token migration, and the 89 selected Web Forms source files.

## Receipt and payment alignment

The initial comparison found that the mobile API used the legacy
`dbo.Receipts`/plural payment model while the source Web Forms application uses
`dbo.New_Receipts` and singular `dbo.Payment`. The source model is now canonical
for the mobile API. Receipt reads, creation, financial summaries, receipt
history/deletion checks, payment-order persistence/finalization, and payment
verification use those source tables and source settlement fields.

The API serializes receipt numbering per market and financial year with the
source `New_Receipts.MarketLastNumber` field. It persists PTN and the previous,
current, payable, received, and remaining amounts; payment transaction rows
reference the receipt number because the source `Payment.ReceiptId` foreign
key still targets the legacy `dbo.Receipts` table. Customer lookup validates
the PTN, receipt type, active market, property mapping, and ambiguity before
receipt issuance. Unresolved Market-2 mappings fail closed.

To keep those transactions visible outside the mobile client, the copied Web
Forms financial summary, receipt history, PDF, and verification queries now
also match `Payment.TransactionReference` to `New_Receipts.ReceiptNumber` while
preserving the existing `ReceiptId` join for legacy rows.

The API also uses the source receipt fields for expiring PDF download tokens
and SMS resend status. PDF delivery still proxies the deployed Web Forms PDF
service. Live PDF hosting, live SMS, and online gateway transactions were not
exercised.

The source Khulijaga flow requires a verified market mapping and
market-specific rent/tax/fee data. The imported Market-2 data still has no
verified market mapping, so mobile Khulijaga issuance remains disabled; no
fallback rate or mapping was invented.

## Configuration and deployment dependencies

- The mobile API and Flutter dependency manifests were not changed.
- Web Forms retains its `QRCoder` 1.10.0 dependency. Local connection strings
  and integration secrets must be supplied through ignored configuration files
  based on the checked-in examples.
- SQL files under `webforms/database/` are deployment inputs, not automatic
  migrations. The local SQL Server backup was verified with `RESTORE VERIFYONLY`
  before applying `database/migrations/20261215_receipt_request_idempotency.sql`
  and `database/migrations/20261229_mobile_refresh_tokens.sql`. Both additive
  migrations were applied; no Web Forms database script was run.
- The Web Forms application requires IIS and .NET Framework 4.8. Imported
  workbooks must be supplied by an authorized administrator at runtime.
- iOS builds and POS-terminal compatibility were not tested in this Windows
  environment.

## Validation performed

- `dotnet test api\Mandai.Api.Tests\Mandai.Api.Tests.csproj`: passed, 68 tests.
- `flutter analyze`: passed with no issues.
- `flutter test`: passed, 37 tests.
- Web Forms Release build: passed with 0 warnings and 0 errors.
- The local API health/readiness endpoint returned `Healthy` while connected to
  `localhost\SQLEXPRESS02` / `MandaiSystemDb`. The required source receipt,
  payment, idempotency, and refresh-token schema was present after migration.
- The first device OTP verification reached the API but returned HTTP 500
  because `dbo.RefreshTokens` was absent. The checked-in refresh-token
  migration was applied after backup verification; a transaction/rollback
  schema smoke test confirmed a refresh token can be inserted without leaving
  a row behind. Development OTP was enabled with SMS mode `LogOnly`; no live
  SMS was sent. Successful OTP verification was not retried.
- Debug APK built with `API_BASE_URL=http://127.0.0.1:5046`, installed, and
  launched on Android 17 device `92b3044a` (CPH2691). ADB reverse forwarding
  for port 5046 was confirmed and the app process started. The updated API's
  readiness check returned `Healthy`; a direct device-shell HTTP probe was
  unavailable because the device's `toybox` does not include `wget`.
- iOS was not built or tested in this Windows environment.
- No receipt/customer test records were written and no authenticated
  create/payment flow was completed on the device. No live payment was sent.
  Web Forms was compiled but not deployed to IIS.

## Remaining work

Remaining limitations: mobile Khulijaga issuance requires verified Market-2
mapping and pricing; Web Forms requires IIS deployment; live SMS/payment
provider flows and iOS builds require their respective environments. Delivery
is targeted to `main`; commit and push results are reported separately.

## Latest source synchronization — 2026-12-30

The source repository was fetched from `Nadgiri2009/mandai_1` branch `main` at
`ad2a14e3fab112786ef237b15fc529702f29c18b`. Relative to the already-integrated
source snapshot `851c7cced8da70c219ed2c174553e31e552d712d`, the upstream delta
is commits `ae96595` and `ad2a14e`. The source contains Web Forms changes, not
Flutter or API code, so these changes were adapted rather than copied into the
mobile application.

The latest Web Forms report, dashboard, audit-log, customer, receipt branding,
and security/access updates were applied. The source logo was added to the
explicit Web Forms content list so it is included in deployment. Mobile reports
now send separate report-filter and grouping values, show pending balance and
base/tax/Parvana totals, and preserve the available report breakdown fields.
Existing installations now reset the old saved locale to English once; future
English/Marathi choices persist, and the login screen has a language selector.
The source's Employee `Report.View` grant is available as
`database/migrations/20261230_employee_report_view_permission.sql`; it has not
been applied to the database.

Validation for this synchronization:

- API Release test suite: 76 passed, 0 failed.
- Flutter analysis: no issues found; Flutter test suite: 43 passed.
- Web Forms Release build: succeeded with 0 warnings and 0 errors.
- The Debug API test build could not write its output because the running API
  process held the Debug binaries. The tests passed in Release without
  interrupting that process.
- Android debug APK built, installed, and launched on CPH2691 with the local
  API; readiness was healthy and hot restart succeeded. iOS was not built in
  this Windows environment.
- No live receipt, payment, or SMS workflow was performed.

No source permission SQL was executed and no live payment, SMS, or receipt
workflow was initiated.

## Receipt parity follow-up — 2026-12-31

The receipt implementation was compared again with source `main` at
`ad2a14e3fab112786ef237b15fc529702f29c18b`. The mobile API now offers the
source receipt types, while keeping creation permission checks on receipt
type listing, quote, cash creation, payment-order creation, and payment
verification. Market-scoped access also honors active assignment dates.

Receipt pricing and validation now follow the source rules:

- OTA, Gale, and Khulijaga quotes use the latest committed Market-2 import,
  match the selected market and source identifiers, and use the imported rent,
  tax, and fee values. Khulijaga may use its market-specific GST/fee settings
  when the imported values are absent. Tax lines are rounded to whole rupees
  away from zero; missing or ambiguous source/pricing data returns an error
  rather than a fallback amount.
- Hawker receipts use the fixed ₹25 amount with zero CGST, SGST, and Parvana
  fee. Non-Pheri receipt creation still requires its source/property number.
- Pheri receipts require configured fixed base and tax amounts. Rate overrides
  are permission-based; the legacy hard-coded pricing defaults are not used.
- Flutter requires PTN for Market-2 receipt submission, shows the mapped Gale
  number, keeps Peth mandatory and Zone optional, and displays source-specific
  quote breakdowns. Hawker amount remains fixed in the form.

The older statement that Khulijaga was entirely unsupported is superseded:
the mobile path is implemented, but issuance intentionally fails closed until
the selected PTN/source number has an active market mapping and verified
pricing configuration. The current database's data quality was not re-audited
in this follow-up.

One known mobile parity gap remains: Flutter does not yet consume
`dbo.ReceiptFieldConfiguration` for administrator-configured visibility,
requiredness, display order, field types, and receipt-type conditions. Its
current form applies the verified source defaults (including required Peth and
optional Zone) rather than runtime field configuration. The field-configuration
SQL remains a deployment input and was not applied.

Follow-up validation:

- API Release tests: 78 passed, 0 failed.
- `flutter analyze`: no issues; full Flutter suite: 44 passed.
- Android debug APK build: succeeded.
- No live database migration, receipt, payment, or SMS was performed. iOS was
  not built in this Windows environment.

## Sign-in and runtime receipt configuration follow-up — 2026-12-31

Android debug now defaults to `http://127.0.0.1:5045`, which is reachable from
a USB-connected device when `scripts/prepare-android-dev.ps1` sets up ADB
reverse forwarding. The prior default `10.0.2.2` only addressed an Android
emulator, explaining why a physical phone could not reach the local API.
Release builds still require the actual deployed HTTPS API URL through
`API_BASE_URL`; no production host was provided, so none was fabricated.

OTP delivery failures now return an explicit gateway error rather than a
success-shaped response. The local database audit found active accounts for
Employee (1), Market Officer (4), and SuperAdmin (1), but none for Admin,
Auditor, or Market Supervisor. No accounts or permissions were changed, and no
real account was used for sign-in testing. OTP delivery and successful
authentication therefore remain unverified; a valid active account and
working OTP delivery are still required to authenticate.

The mobile receipt form now consumes `GET /api/v1/receipt-field-configuration`.
It applies source field ordering, labels, visibility, types, requiredness, and
receipt-type conditions; the API applies the same configured required-field
checks to final cash receipts and Razorpay orders. System-required source
fields remain visible/required, and Market-2 PTN remains mandatory in Flutter.
The endpoint is backed by the existing `dbo.ReceiptFieldConfiguration` table;
the API does not create or alter that table.

Follow-up validation:

- API Release tests: 85 passed, 0 failed.
- `flutter analyze`: passed with no issues.
- Full Flutter test suite: 46 passed.
- Android debug API build and APK build: passed. APK installed and launched on
  CPH2691 (`92b3044a`); ADB reverse forwarding was confirmed and the local API
  readiness endpoint returned `Healthy`.
- No live sign-in, OTP, SMS, payment, receipt, or account provisioning was
  performed. iOS was not built or tested in this Windows environment.

## Receipt verification schema fix — 2026-12-31

While running the Android app, the API returned an unexpected server error
during Razorpay payment verification. The gateway payment lookup returned
success and verification proceeded to `CreatePaidReceiptAsync`, where SQL Server
reported that `dbo.New_Receipts.OwnerPermanentLocationSnapshot` did not exist.
The receipt/payment database transaction rolled back, so the API did not
finalize the receipt. The source schema script added the matching property
field but had omitted this nullable receipt snapshot column.

Added `webforms/database/receipt_owner_permanent_location_snapshot.sql`, an
idempotent, database-restricted additive migration, and documented it as a
prerequisite in the API README. Applied the migration to the local
`MandaiSystemDb`; SQL metadata confirmed the column and all 14 receipt snapshot
columns used by the mobile API are present. The API test suite passed (85/85).

The gateway lookup had already validated the payment as captured before receipt
finalization failed. The mobile receipt screen now offers **Check existing
online payment** when an error is displayed. Its authenticated recovery route
checks only the signed-in creator's pending orders and finalizes only when
exactly one gateway payment is captured and matches the stored order and
amount; it never creates a new payment. If multiple captures match, it stops
for administrator review. Do not submit a new payment for this receipt.

The API tests passed (87/87). The local Android app and API were left running
for retest. No production database was changed.
