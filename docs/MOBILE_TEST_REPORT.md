# Mobile Test Report

**Reviewed:** 2026-12-15

## Verification run for the receipt correction

| Check | Result |
|---|---|
| `flutter analyze` | Passed; no issues found. |
| `flutter test` | Passed: 18 tests. PDF tests emitted the existing notice that built-in Helvetica fonts do not support Unicode. |
| `dotnet test api\Mandai.slnx --no-restore -p:BaseOutputPath=<temporary>\` | Passed: 37 tests; API and test project compiled using isolated output. |
| `dotnet build api\Mandai.slnx --no-restore -p:BaseOutputPath=<temporary>\` | Passed: 0 warnings, 0 errors. |
| `flutter build apk --debug --dart-define=API_BASE_URL=http://localhost:5045` | Passed. Debug APK: `build\app\outputs\flutter-apk\app-debug.apk`. |

## Behavior covered

- Admin manual entry when OTA/Gale base configuration is missing, employee
  read-only/blocking behavior, and single configuration messaging.
- Market/type changes clear the prior amount and quote; manual amount edits
  refresh server quotes and GST breakdown.
- Responsive New Receipt form at 320, 360, 390, 430, 600, 768 and 1024
  logical-pixel widths.
- Empty/zero/negative amount handling and a UI double-tap guard.
- Selecting OTA displays the OTA amount, CGST, SGST, fee and total; switching
  to Gale updates the visible amount label.
- Pheri displays its own main amount and fixed tax lines without an OTA/Gale
  fee.
- Idempotency key validation, payload hashing and completed-response
  serialization/replay are covered by API unit tests.
- API pricing unit tests cover OTA/Gale 9% tax rounding, fee inclusion,
  Admin-only manual pricing, fixed-base precedence, RateCard fallback,
  Pheri legacy defaults and SQL decimal amount precision.
- Request serialization carries Pheri particulars and the requested base
  amount.

## Not run / not proven

- No development/test SQL Server integration was run. The current live
  Parvana fee and DAV College/Gale fixed/rate-card records were not queried;
  the API reads the fee from `OtaGaleParvanaConfiguration` row 1 at quote and
  create time, and the RateCard SQL applies the UTC effective-date rules.
- The API role checks were not exercised as HTTP integration tests with
  separate database-backed administrator and employee accounts.
- No development/test SQL Server integration was run for duplicate concurrent
  HTTP requests. API idempotency behavior was unit-tested at the key/hash and
  response-serialization layer; database locking and replay require integration
  verification after migration deployment.
- The additive migration
  `database/migrations/20261215_receipt_request_idempotency.sql` was created
  but not executed, per approval. Deploy it before the updated API; without it,
  the receipt-creation endpoints cannot access their idempotency table.
- No cash receipt, Razorpay test payment, ACL SMS or payment reconciliation
  was executed.
- No Android emulator/physical device was connected; the APK build succeeded,
  but installation/device behavior was not verified.
- iOS build/device validation requires macOS and Xcode and was not available.
- No production or development database schema/data was modified during this
  work.

## Local development and earlier verified checks

- Start the API with `dotnet run --project api\Mandai.Api --launch-profile http`.
  The local development profile uses port 5045; OpenAPI is available at
  `http://localhost:5045/openapi/v1.json`.
- Run Flutter web with
  `flutter run -d chrome --web-port 8081 --dart-define=API_BASE_URL=http://localhost:5045`.
  Development CORS permits HTTP loopback hosts on dynamic local ports only;
  non-local origins are not allowed by that rule.
- Development OTP is enabled only for local testing and returns codes only to
  loopback callers. Configure with
  `dotnet user-secrets set "Auth:EnableDevelopmentOtp" "true" --project api\Mandai.Api`.
  Never expose Development OTP or the API publicly. On an Android emulator,
  `adb reverse tcp:5045 tcp:5045` allows loopback OTP testing.
- The previous session verified the local API and Flutter web app returned
  HTTP 200, tested localhost CORS success and external-origin denial, and
  completed loopback Development OTP login for two active accounts. Those
  checks did not create receipts or payments.
- The final APK built in this session is a debug artifact, not a Play Store
  release. A connected Android device/emulator is still required for install
  validation. iOS builds require macOS and Xcode.
