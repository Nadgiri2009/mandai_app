# Implementation Status

## Implemented in this workspace

### Flutter client

- Responsive SMC-logo splash and native Android/iOS launch assets, plus
  generated Android/iOS launcher icons using the supplied SMC image.
- Riverpod state management, GoRouter navigation, Material 3 styling, Dio API
  client, secure token storage, OTP sign-in, session restoration/refresh, and
  sign-out.
- Responsive dashboard, market and customer search/details, receipt search,
  quote/create/details, cash and Razorpay flows, receipt PDF share/print, and
  receipt SMS resend. The mobile PDF uses authorized receipt details and
  server-calculated amounts.
- Reports and audit-log screens with filters and paging. Audit and reports
  routes are connected; server authorization remains authoritative.
- Profile, assigned-market and permission display, English/Marathi locale
  selection, and adaptive bottom-navigation/navigation-rail shell.
- Optional local-demo OTP mode is guarded by the Development environment and
  loopback requests and one configured demo account; production OTP/SMS
  behavior remains unchanged.

### API

- A new ASP.NET Core 10 ADO.NET API project is present under `api/`.
- Implemented OTP/JWT endpoints, user/permission/market/receipt-type reads,
  dashboard, customer and receipt APIs, report and audit reads, Razorpay order
  and server-side verification, PDF proxy/download-token flow, SMS resend,
  and read-only master-data endpoints.
- SQL Server remains the data store. No production schema or reference-project
  files were changed.

## Known incomplete work and external dependencies

- Master data is read-only in the API; market, employee, GST/fee, role and
  permission mutation workflows are not implemented. The Flutter Masters
  link is intentionally not exposed until those operations exist.
- The API does not implement Razorpay webhook reconciliation. Payment order
  and verification calls require live Razorpay credentials and provider
  connectivity to validate end-to-end. Receipt/payment rows and pending-order
  completion now commit in one SQL transaction in the API.
- An additive migration for older assignment schemas and missing PDF/SMS/
  pending-payment support tables is available at
  `database/migrations/20261215_mobile_api_support.sql`. It has not been
  applied; inspect the target database and obtain approval before running it.
- SMS resend requires ACL credentials and live provider configuration. The
  direct API PDF proxy requires the existing receipt PDF service, public
  HTTPS URL and download-token expiry configuration; the mobile share/print
  actions generate a receipt PDF locally from authorized server data. Live
  provider and real-device printing integrations have not been tested. The
  generated PDF uses built-in Latin fonts; Marathi names need an approved
  Devanagari font asset to render reliably.
- Real OTP SMS delivery is currently blocked from this host because outbound
  TLS to the ACL gateway timed out. The local demo OTP does not test SMS.
- Razorpay end-to-end payment tests require configured Razorpay test keys and
  outbound gateway access. No real or test payment was submitted.
- Read-only API routes were exercised against the locally configured
  `MandaiSystemDb` after demo login. No receipt, payment, SMS, or master-data
  writes were made; confirm this database is approved for development before
  testing any write workflow.
- Localization infrastructure and language selection exist, but several
  screen labels/messages remain English and Marathi coverage is incomplete.
- No complete end-to-end mobile/API test environment is configured. Flutter
  unit/widget tests cover PDF generation, receipt labels, API configuration
  and splash responsiveness; API unit tests cover selected logic, not live
  SQL/provider workflows.
- iOS compilation requires macOS and Xcode; it has not been verified on this
  Windows host.
- No release signing, production deployment, or real-device printer/POS
  verification has been performed. ICICI POS integration remains future work
  pending device specifications.

## Verification on this Windows host

- `dotnet build api\\Mandai.slnx --no-restore`: passed with 0 warnings and 0
  errors after the OTP allowlist and receipt-list query fix.
- `dotnet test api\\Mandai.slnx --no-restore`: passed (15 tests), including
  loopback and demo-account OTP guard cases.
- `dotnet build api\\Mandai.slnx --no-restore`: passed after the atomic payment
  finalization change (0 warnings, 0 errors).
- `flutter analyze`: passed with no issues.
- `flutter test`: passed (5 tests, including receipt PDF generation and unpaid
  receipt rejection).
- `dotnet test api\\Mandai.slnx --no-build`: passed (16 tests), including the
  Pheri particulars JSON contract.
- Local Development OTP login succeeded for the configured demo account.
  Dashboard, markets, receipts, reports, audit logs, profile, and Marathi
  language selection loaded from the local API/database. The initial receipt
  list query had a SQL syntax error; it was corrected and the list then loaded.
  Empty receipt submission was blocked by field validation; no receipt was saved.
- ACL SMS and Razorpay payment flows were not submitted; provider access/test
  credentials are unavailable. Razorpay is a native plugin and cannot be
  validated by the Flutter web run.
- `flutter build apk --debug`: passed; output is
  `build/app/outputs/flutter-apk/app-debug.apk`.
- Android build reported Java 8 source/target deprecation warnings from the
  current Android toolchain/dependency; the APK build succeeded.

These checks do not establish production readiness or live backend/provider
integration.
