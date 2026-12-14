# Implementation Status

## Implemented in this workspace

### Flutter client

- Responsive SMC-logo splash and native Android/iOS launch assets, plus
  generated Android/iOS launcher icons using the supplied SMC image.
- Riverpod state management, GoRouter navigation, Material 3 styling, Dio API
  client, secure token storage, OTP sign-in, session restoration/refresh, and
  sign-out.
- Responsive dashboard, market and customer search/details, receipt search,
  quote/create/details, cash and Razorpay flows, PDF share/print, and receipt
  SMS resend.
- Reports and audit-log screens with filters and paging. Audit and reports
  routes are connected; server authorization remains authoritative.
- Profile, assigned-market and permission display, English/Marathi locale
  selection, and adaptive bottom-navigation/navigation-rail shell.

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
  connectivity to validate end-to-end.
- SMS resend requires ACL credentials and live provider configuration. PDF
  retrieval requires the existing receipt PDF service, public HTTPS URL and
  download-token expiry configuration. These live integrations have not been
  tested.
- API SQL operations have not been exercised against a development/test
  database. Existing database schema compatibility and data-specific behavior
  still require owner-provided test access.
- Localization infrastructure and language selection exist, but several
  screen labels/messages remain English and Marathi coverage is incomplete.
- No complete end-to-end mobile/API test environment is configured. Current
  automated Flutter tests cover the responsive splash; API unit tests cover
  selected logic, not the live SQL/provider workflows.
- iOS compilation requires macOS and Xcode; it has not been verified on this
  Windows host.
- No release signing, production deployment, or real-device printer/POS
  verification has been performed. ICICI POS integration remains future work
  pending device specifications.

## Verification on this Windows host

- `dotnet test api\\Mandai.slnx --no-restore`: passed (13 tests).
- `flutter analyze`: passed with no issues.
- `flutter test`: passed.
- `flutter build apk --debug`: passed; output is
  `build/app/outputs/flutter-apk/app-debug.apk`.
- Android build reported Java 8 source/target deprecation warnings from the
  current Android toolchain/dependency; the APK build succeeded.

These checks do not establish production readiness or live backend/provider
integration.
