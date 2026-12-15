# Mandai Mobile Project History and Run Guide

**Last updated:** 2026-12-15 (Asia/Kolkata)  
**Workspace:** `mandai_app`  
**Reference:** `https://github.com/Nadgiri2009/mandai_1.git` (read-only)

This is the single maintained document in `docs/`. Entries are dated newest
last so changes, test evidence, configuration and outstanding dependencies can
be followed without consulting several overlapping reports.

## Project scope and source of truth

The open workspace contains a Flutter/Dart Android and iOS client and a new
ASP.NET Core 10 Web API using ADO.NET and the existing SQL Server schema. The
reference Web Forms application remains the source for business behavior and
was only inspected. It is not modified, deployed, or pushed by work in this
workspace. The SQL Server remains authoritative; Flutter never connects to it
directly. No production schema change is approved by this document.

## Existing workflow and authorization

- Users authenticate with a registered mobile number and one-time code.
  Accounts and roles are read from SQL Server; inactive users cannot sign in.
- `SuperAdmin` has the broad administrative role in the inspected source.
  Market Officers are scoped to active market assignments in the API. Employee
  receipt data is scoped to the logged-in employee. API authorization is
  authoritative; hiding a mobile menu item is not access control.
- OTA/Gale receipts use configured base amounts, 9% CGST, 9% SGST and the
  configured OTA/Gale Parvana fee. Amounts, tax, totals and receipt numbering
  are calculated server-side.
- Pheri Parvana is a separate restricted workflow with applicant address,
  business type, validity, particulars and configured account head. The
  reference restricts it to a designated active account; the API keeps this
  restriction in server configuration and never trusts a client role/flag.
- Cash receipt creation is server-side. Razorpay orders use server-calculated
  amounts; the API checks the signature and confirms captured payment with the
  provider before finalizing a receipt. Receipt/payment/order finalization is
  transactional and duplicate completion is guarded.
- Receipt lists, details, reports, audit, PDF and SMS operations are
  permission/scoping checks on the server. No successful live payment, ACL
  message, production receipt, or migration is claimed unless explicitly
  recorded below.

## Implemented workspace capabilities

### Flutter

- Material 3, Riverpod, GoRouter, Dio, secure token storage, responsive
  navigation, English/Marathi localization infrastructure and SMC branding.
- OTP login/session restoration, dashboard, market/customer screens, receipt
  quote/create/detail/list, cash/Razorpay flows, PDF share/print, reports,
  audit and profile.
- Receipt forms validate customer, market and receipt-specific fields. The
  property-number input has been removed; OTA/Gale receipts still receive an
  internal property link from the API.

### API

Implemented routes include auth (`request-otp`, `verify-otp`, `refresh`,
`logout`), user/permission/market/receipt-type reads, dashboard, customer
search/details, receipt quote/list/create/details/void/delete/PDF/SMS resend,
Razorpay order/verification, reports, audit logs and read-only master reads.
API responses use camel-case DTOs; SQL inputs are parameterized.

### Database and integration boundaries

- SQL Server is the only system of record. API data access uses ADO.NET;
  Entity Framework and Docker are not used.
- An additive migration exists at
  `database/migrations/20261215_mobile_api_support.sql` for older assignment
  schemas and PDF/SMS/pending-payment support tables. It has not been run.
- No production database/schema was modified. Do not apply a migration before
  confirming the target, making a restorable backup, and testing a disposable
  development copy.
- SMS configuration uses the existing ACL settings (`Sms:*`). Razorpay uses
  the existing `Razorpay:KeyId` and `Razorpay:KeySecret`. The changes below
  leave both integrations and their credentials untouched.

## Configuration and running locally

Keep credentials in .NET user-secrets or the deployment secret store, never
tracked files. Required deployment settings include `Jwt:SigningKey` (at
least 32 bytes), `ConnectionStrings:MandaiDb`, ACL SMS credentials, Razorpay
credentials and the restricted Pheri identity. Do not put production secrets
in the Flutter app.

From the project root, run the API:

```powershell
dotnet run --project api\Mandai.Api --launch-profile http
```

The development API listens on `http://localhost:5045`; OpenAPI is at
`http://localhost:5045/openapi/v1.json`. Run Flutter web in another terminal:

```powershell
flutter run -d chrome --web-port 8081 --dart-define=API_BASE_URL=http://localhost:5045
```

In debug builds, Flutter defaults to `localhost:5045` on desktop/web and
`10.0.2.2:5045` on the standard Android emulator. Supply
`--dart-define=API_BASE_URL=http://<development-host>:5045` for a different
development host. HTTP and Android cleartext are allowed only for debug builds;
non-debug builds require HTTPS. The API's development OTP is loopback-only, so
an Android device/emulator must use a local forwarding setup for that OTP path.
For an Android emulator, run `adb reverse tcp:5045 tcp:5045` and build with
`--dart-define=API_BASE_URL=http://localhost:5045` to keep OTP requests
loopback-only. Do not expose a development API or its OTP response to a
LAN/public network. The local Development OTP mode is enabled with:

```powershell
dotnet user-secrets set "Auth:EnableDevelopmentOtp" "true" --project api\Mandai.Api
```

## APK output

Build a debug APK from the workspace root:

```powershell
adb reverse tcp:5045 tcp:5045
flutter build apk --debug --dart-define=API_BASE_URL=http://localhost:5045
```

Expected output:

`build\app\outputs\flutter-apk\app-debug.apk`

The verified debug APK from this run is approximately 263.8 MiB.

This is a debug build, not a Play Store release. `adb reverse` requires a
connected Android device/emulator with Android Platform Tools installed. A
physical Android device requires a reachable development host and a separately
approved secure API/OTP setup. iOS builds require macOS and Xcode.

## Date-wise change and verification log

### 2026-12-12 — Initial system inspection and architecture

- Inspected the read-only Web Forms source, schema scripts, receipt/payment/
  SMS/PDF flows, permissions and the Flutter workspace.
- Recorded that the reference app does not expose a mobile Web API. Established
  the separate Flutter + ASP.NET Core API architecture without replacing the
  legacy app or directly connecting Flutter to SQL Server.
- Identified role-specific visibility, the special Pheri authorization, and
  schema compatibility concerns for `EmployeeMarketAssignment`.

### 2026-12-15 — API and receipt foundations

- Added mobile API flows for authentication, markets, customers, receipts,
  reporting, audit, PDF/SMS and Razorpay order/verification.
- Made Razorpay finalization transactional across pending order, receipt and
  payment records. Added an additive, unexecuted migration for API support
  tables and older assignment schemas.
- Corrected receipt data to use `ReceiptDetails.Particulars`. Updated receipt
  display/PDF amounts and Pheri particulars; PDF actions use server-returned
  receipt details. No live SMS/payment/database write was performed.
- Flutter validations recorded earlier: `flutter analyze` passed; `flutter
  test` passed 5 tests; debug APK build passed. API build passed with zero
  warnings/errors; API tests passed 16 tests after the particulars contract
  test was added. These checks do not prove live provider or production
  behavior.

### 2026-12-15 — Access and Pheri account

- The supplied access screenshot identifies SuperAdmin as the complete-data
  role and a separate Market Officer account as Pheri-only. The API retains
  server-side Pheri identity matching; the matching identity is kept in local
  user-secrets, not committed to code or documentation.
- Pheri remains available only to the configured active account. The
  reference checkout remains read-only.

### 2026-12-15 — Form, local OTP, and connectivity update

- Removed the property-number field from the Flutter receipt form. For older
  clients, an explicitly supplied OTA/Gale number remains accepted. If omitted,
  the API creates/reuses an internal `MOB-AUTO-<customer-id>` property key
  within the existing required schema; it is not shown as a customer property
  or on receipt details. This preserves the required receipt/property foreign
  key without asking staff for an unnecessary number.
- Updated quote, cash-create and Razorpay-order validation to accept the
  omitted property number. No DB schema change is required.
- Enabled local Development OTP for any active registered mobile account.
  The OTP remains hashed, expires in five minutes, and retains attempt/rate
  limits. The generated code is returned only to loopback callers in the
  Development environment. No allowlisted demo number is required. With this
  mode disabled, existing ACL SMS behavior is unchanged.
- Fixed the Android emulator debug API default to `10.0.2.2:5045` and allowed
  debug-only HTTP/cleartext. Non-debug builds still require HTTPS. No
  Android emulator/device was connected to this host, so physical-device
  connectivity and the loopback OTP path were not verified.
- SMS and Razorpay integration code/configuration were not changed.

### 2026-12-15 — Flutter browser CORS error

- The reported “Could not reach the Mandai server” browser error was caused by
  Development CORS accepting only `localhost:8081` and `127.0.0.1:8081`, while
  `flutter run` selects a different localhost port for Chrome/other browsers.
- Development CORS now allows HTTP origins only when the parsed host is
  loopback, in addition to the configured origins. A random localhost port
  receives the required CORS headers; a remote origin does not. This does not
  widen CORS in non-Development environments.

## Current validation record

Update this section after each meaningful run, including failed attempts.

| Date | Command/check | Result |
|---|---|---|
| 2026-12-15 | `flutter analyze` | Passed; no issues. |
| 2026-12-15 | `flutter test` | Passed; 6 tests. Existing PDF test output notes that built-in Helvetica fonts do not support Unicode/Marathi. |
| 2026-12-15 | `dotnet build api\Mandai.slnx --no-restore` | Passed; 0 warnings and 0 errors. |
| 2026-12-15 | `dotnet test api\Mandai.slnx --no-build` | Passed; 16 tests. |
| 2026-12-15 | Local API OpenAPI and Flutter web server | Both returned HTTP 200 at ports 5045 and 8081. |
| 2026-12-15 | Development CORS preflight | Random localhost origin and configured 8081 origin returned `Access-Control-Allow-Origin`; `http://example.com` did not. |
| 2026-12-15 | Local Development OTP request + verification | Passed for two distinct active login accounts from loopback. OTPs and access tokens were not printed. This records login audit events; no receipt or payment was created. |
| 2026-12-15 | `flutter build apk --debug --dart-define=API_BASE_URL=http://localhost:5045` | Passed; output is `build\app\outputs\flutter-apk\app-debug.apk`. |
| 2026-12-15 | Android installation/device check | Not run; no Android device/emulator was connected. Use `adb reverse tcp:5045 tcp:5045` for local loopback OTP testing on an emulator. |
| 2026-12-15 | Cash/Razorpay/SMS/PDF financial workflows and schema migration | Not run; no financial writes, provider transactions/messages or migration were attempted. |
| 2026-12-15 | Intermediate validation attempts | An initial Flutter test run lacked the platform test import, and an API test build found a duplicate `[Fact]`; both were fixed before the passing final runs. A long PowerShell readiness probe was cancelled; direct HTTP and CORS checks then passed. |
| 2026-12-15 | CORS verifier attempt | First assertion script misread captured native curl output; direct header inspection then confirmed both localhost origins allowed and external origin denied. |

## Remaining gaps and blockers

- The local SQL Server accepted the OTP/login reads and login-history write, but
  no approved disposable clone was available for receipt/property writes,
  payment finalization, void/delete, or migration execution.
- ACL SMS delivery/resend and Razorpay test payment flows need provider
  connectivity and approved test credentials. They have not been tested here.
- No webhook/payment-reconciliation worker exists; recovery rules require
  business confirmation.
- PDF receipt download proxy depends on configured HTTPS legacy hosting and
  database support tables. Built-in PDF fonts may not render Marathi reliably.
- Mobile master endpoints are read-only; employee/market/role assignment
  mutations need verified rules and audit requirements.
- Full Marathi localization and iOS build/device validation remain outstanding;
  iOS requires macOS/Xcode.
- Development OTP is only for local testing. Do not use it to authenticate
  production users or expose it beyond loopback.
