# Mobile Test Report

**Reviewed:** 2026-12-15

## Verification run for the receipt correction

| Check | Result |
|---|---|
| `flutter analyze` | Passed after the final receipt UI changes; no issues found. |
| `flutter test` | Passed: 8 tests, including OTA/Gale type switching and Pheri amount-section tests. PDF tests emitted the existing notice that built-in Helvetica fonts do not support Unicode. |
| `dotnet test api\Mandai.Api.Tests\Mandai.Api.Tests.csproj --no-restore -p:BaseOutputPath=bin\verify\` | Passed: 23 tests. This also compiled the API and test project. The separate output directory was used because the already-running API process had its normal build output locked. |
| `dotnet build api\Mandai.slnx --no-restore -p:BaseOutputPath=bin\verify\` | Passed: 0 warnings, 0 errors. |
| `flutter build apk --debug --dart-define=API_BASE_URL=http://localhost:5045` | Passed. Debug APK: `build\app\outputs\flutter-apk\app-debug.apk` (263.9 MiB). |
| Initial `dotnet test ... --no-restore` | Failed before running tests because the active `Mandai.Api` process locked `Mandai.Api.exe`. It was not stopped; the isolated-output test run passed. |

## Behavior covered

- Selecting OTA displays the OTA amount, CGST, SGST and total.
- Switching to Gale updates the visible amount label.
- Pheri displays its own main amount and fixed tax lines without an OTA/Gale
  fee.
- API pricing unit tests cover OTA/Gale 9% tax rounding and fee inclusion,
  Pheri legacy defaults, fixed-base restrictions, admin override reason and
  SQL decimal amount precision.
- Request serialization carries Pheri particulars and the requested base
  amount.

## Not run / not proven

- The API authorization checks were not exercised as HTTP integration tests
  using separate authorized and unauthorized database-backed users.
- No cash receipt, Razorpay test payment, ACL SMS, database migration or
  payment reconciliation was executed.
- No Android emulator/physical device was connected; the APK build succeeded,
  but installation/device behavior was not verified.
- iOS build/device validation requires macOS and Xcode and was not available.
- The API uses the existing SQL Server configuration. No production schema or
  data was modified during this audit.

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
