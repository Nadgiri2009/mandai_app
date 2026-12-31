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
