# Mandai

Mandai contains the Flutter Android/iOS application, its ASP.NET Core API, and
the companion ASP.NET Web Forms application. The Web Forms application is kept
separate from Flutter's `web/` build so each client retains its own runtime and
deployment model.

## Projects

- `lib/`, `android/`, and `ios/`: Flutter mobile application.
- `api/`: ASP.NET Core API used by the mobile application.
- `database/migrations/`: additive migrations for the mobile API.
- `webforms/`: ASP.NET Web Forms application (.NET Framework 4.8), its SQL
  scripts, and Web Forms-specific documentation.

## Mobile development

Install the Flutter SDK, then run:

```powershell
flutter pub get
flutter analyze
flutter test
flutter run
```

For a USB-connected Android device or Android emulator with the local API, run:

```powershell
.\scripts\run-android-dev.ps1
```

The launcher starts the local API when it is not healthy, detects the connected
Android target, applies ADB reverse forwarding for a USB device, and passes the
correct API URL to Flutter. For multiple connected targets, pass
`-DeviceId <adb-device-id>`. Never use a local HTTP endpoint in a production
build.

## API

Build and test the API solution with:

```powershell
dotnet test .\api\Mandai.slnx
```

API settings and local database connectivity are documented in
[`api/Mandai.Api/README.md`](./api/Mandai.Api/README.md). Keep credentials in
local or deployment secret stores, not in tracked configuration.

## Web Forms application

The Web Forms application targets .NET Framework 4.8 and IIS. See
[`webforms/docs/README.md`](./webforms/docs/README.md) and
[`webforms/docs/DEPLOYMENT.md`](./webforms/docs/DEPLOYMENT.md) for project,
database, authentication, and deployment details.

The SQL files under `webforms/database/` are deployment inputs, not automatic
migrations. Review the target database and take a verified backup before
applying any script. The source-aligned mobile API requires the additive
`database/migrations/20261215_receipt_request_idempotency.sql` and
`database/migrations/20261229_mobile_refresh_tokens.sql` migrations; both were
applied to the local `MandaiSystemDb` after verifying its backup. No Web Forms
database scripts or receipt/customer test records were applied.
Imported Excel workbooks are supplied by an authorized administrator at
runtime; customer and receipt datasets are not bundled in source control.

See [`docs/integration/2026-12-29-mandai-source-sync.md`](./docs/integration/2026-12-29-mandai-source-sync.md)
for the source comparison, implementation details, validation results, and
remaining deployment limitations.
