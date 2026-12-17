# Mandai Production Deployment Guide

**Last updated:** 2026-12-17  
**Scope:** ASP.NET Core API on IIS, SQL Server, Android release and Google Play, iOS release, and gateway credential storage.

This guide documents the deployment path for this repository. It does not publish the API, change the production database, create signing keys, or submit an app to a store.

## 1. Current deployment facts

- The API is `api/Mandai.Api`, an ASP.NET Core Web API targeting `net10.0`, using ADO.NET and SQL Server.
- The database of record is the existing Mandai SQL Server database. Flutter must communicate with the API; it must never connect to SQL Server directly.
- The Android application ID is `mandai.solapurcorporation.org`. It is also the namespace used in the Android build.
- The mobile API URL is compiled into the Flutter application using `--dart-define=API_BASE_URL=...`. Debug builds can use local HTTP; production must use HTTPS with a publicly trusted certificate.
- The Dart SDK constraint in `pubspec.yaml` is `^3.14.0`; use a Flutter SDK that bundles a compatible Dart SDK.
- Android release builds require an existing keystore and all four signing environment variables. The build intentionally fails rather than falling back to the debug key.
- At the last recorded check, `mandai.solapurcorporation.org` resolved, but the Mandai API was not verified there: `/health/live` timed out and `/health/ready` returned 404. Recheck both endpoints after IIS publication.
- The release-signing variables were not available in the build environment at the last check. A signed production APK or AAB has not been produced.

## 2. Production deployment order

Complete these steps in order:

1. Prepare and secure the IIS host and HTTPS binding.
2. Verify SQL Server connectivity and apply only DBA-approved schema changes.
3. Configure the API's production settings and gateway credentials on the server.
4. Publish and smoke-test the API on IIS.
5. Build the mobile release against the verified HTTPS API URL.
6. Test the signed package on representative devices and through Play internal testing.
7. Release to production only after authentication, receipt, and payment checks pass.

Do not point a store release at localhost, a USB reverse tunnel, a private development IP, or an API health URL that has not passed verification.

## 3. Prepare the IIS host

### Requirements

- A supported 64-bit Windows Server with IIS installed.
- The **.NET 10 ASP.NET Core Hosting Bundle** installed on the IIS server. Install the Hosting Bundle after IIS; restart IIS (or the server) after installation.
- An IIS site dedicated to the API, or a dedicated API subdomain such as `api.mandai.solapurcorporation.org`.
- Public DNS for the chosen API hostname and an HTTPS certificate whose name matches that host.
- Inbound TCP 443 permitted through the applicable firewalls. Permit inbound HTTP only if needed for an HTTP-to-HTTPS redirect; do not serve API data over plain HTTP.
- Outbound HTTPS access from the server to the configured SMS provider and Razorpay.
- A production SQL Server route, service identity, and least-privilege database permissions.

If `mandai.solapurcorporation.org` already serves another site, do not overwrite that site. Prefer a separate API subdomain and use that exact HTTPS origin in the mobile build. This API exposes root paths such as `/health/live`; hosting beneath an IIS virtual directory has not been validated in this project. Use a root-bound site or subdomain unless a virtual-path deployment has been explicitly tested.

### Publish the API

Run from the repository root on a machine with the .NET 10 SDK:

```powershell
dotnet test .\api\Mandai.Api.Tests\Mandai.Api.Tests.csproj -c Release
dotnet publish .\api\Mandai.Api\Mandai.Api.csproj -c Release -o .\publish\Mandai.Api
```

Copy the contents of `publish\Mandai.Api` to a protected IIS application directory, for example `D:\WebApps\Mandai.Api`. Do not copy development `appsettings.Development.json` or local secrets to production. Keep the generated `web.config` with the published application; the ASP.NET Core Module uses it to start the API.

If `dotnet publish` places `appsettings.Development.json` in the publish directory, remove that specific file from the staging package before copying it to IIS. In all cases set `ASPNETCORE_ENVIRONMENT=Production`; do not run the production app in Development mode.

In IIS:

1. Create a dedicated application pool for the API.
2. Set **.NET CLR Version** to **No Managed Code**.
3. Use a dedicated app-pool identity or an approved domain service identity.
4. Grant that identity read/execute access to the published files. Grant write access only to explicitly required data/log directories; do not grant broad write access to the application directory.
5. Create or assign the IIS site/application and bind the chosen API hostname to HTTPS port 443 with the correct certificate and SNI configuration.
6. Ensure the site points at the publish directory and the application pool is started.

Do not use the development launch profile or `dotnet run` as the production IIS host.

## 4. SQL Server and schema

- Keep the existing Mandai database as the system of record. Do not create a replacement production database or connect the Flutter app directly to SQL Server.
- Before release, have the DBA confirm the production SQL host, database name, TLS certificate, firewall route, backup, and the identity the API will use.
- Grant the API identity only the database permissions required by the API. Do not use a SQL `sysadmin` account.
- For remote SQL Server with Windows authentication, use an approved domain service identity (or gMSA) that SQL Server recognizes. The default local `IIS AppPool\<PoolName>` virtual identity usually cannot authenticate to a remote SQL Server as a domain identity.
- If SQL authentication is required, store its password as a server-side secret, not in source, a deployment script, or the mobile app.
- Use encryption with a valid SQL Server certificate. Do not carry development-only `TrustServerCertificate=True` into production without a deliberate security review.
- Review `database/migrations/*.sql` against the actual production schema. Back up first, test on staging, then have the DBA apply only approved scripts in the documented order. Do not automatically run migrations at application startup.

Configure the connection as `ConnectionStrings__MandaiDb` in the API host's protected configuration. The API fails during startup if the connection string or JWT signing key is missing.

## 5. Production API settings and secrets

The API reads standard .NET configuration. Double underscores in environment variable names represent configuration nesting. Configure these values for the IIS API process using the organization-approved secret store or protected IIS/server configuration:

| Environment variable | Purpose | Production guidance |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Hosting environment | Set to `Production`. |
| `ConnectionStrings__MandaiDb` | SQL Server connection | Production host/database and approved authentication; use encrypted SQL transport. |
| `Jwt__SigningKey` | Signs access tokens | Generate a unique random secret of at least 32 UTF-8 bytes. Do not reuse a dev key. |
| `Jwt__Issuer` | Token issuer | Keep the configured value `Mandai.Api` unless all token consumers are intentionally changed together. |
| `Jwt__Audience` | Token audience | Keep the configured value `Mandai.Mobile` unless all token consumers are intentionally changed together. |
| `Sms__Mode` | OTP/receipt SMS mode | Use `Live` only after ACL SMS is configured and tested. The repository default is `LogOnly`, which is not live SMS delivery. |
| `Sms__Endpoint` | ACL SMS endpoint | Optional; the API has the ACL endpoint as its default. Override only with the approved provider endpoint. |
| `Sms__Acl__Sender` | ACL sender ID | Obtain from the authorized ACL account. |
| `Sms__Acl__UserId` | ACL account user | Secret; restrict access. |
| `Sms__Acl__Password` | ACL account password | Secret; rotate through the provider when needed. |
| `Sms__Acl__AppId` | ACL application ID | Treat as provider configuration; do not put in Flutter. |
| `Sms__Acl__DltTemplateId` | Approved DLT template | Use the registered template that matches the actual SMS content. |
| `Razorpay__KeyId` | Razorpay key ID | Configure server-side. The API returns the appropriate checkout key to the client when creating an order. |
| `Razorpay__KeySecret` | Razorpay signing/API secret | Secret; server only. Never include it in Dart, assets, APK/AAB, or Play Console fields. |
| `Access__PheriMobileNumber` | Configured Pheri account number | Operational configuration; restrict access and confirm the authorized number. |
| `Access__PheriFullName` | Configured Pheri account name | Operational configuration; confirm against the approved account. |

### Where to put payment and SMS credentials

**Put the ACL and Razorpay credentials on the API server only.** This project has no mobile-side configuration for the SMS password or Razorpay secret, and that is intentional. Flutter calls the API; the API creates and verifies Razorpay orders and sends SMS.

The API currently supports the standard .NET configuration providers, including environment variables. It does **not** currently have an Azure Key Vault or other dedicated vault provider wired in. Preferred order:

1. Use the organization's approved secret manager if the deployment environment can provide these values to the IIS worker process securely.
2. For on-prem IIS, have the server administrator configure the values for the dedicated API application pool using an approved protected configuration process. Restrict read access to IIS/server administrators and the app-pool identity; treat any file or IIS configuration containing values as a secret-bearing file and protect its ACLs and backups.
3. Do not put secret values in `appsettings.json`, `appsettings.Production.json` committed to Git, source code, a public deployment guide, terminal command history, build arguments, screenshots, or chat.

IIS environment-variable entries in `web.config` are not a secrets vault by themselves and may be readable as plaintext by identities with access to that file. If organizational policy requires encrypted-at-rest secrets beyond protected server ACLs, add and review a supported secret-provider integration (or protected configuration provider) before production; do not assume the current API decrypts arbitrary encrypted values.

For local development only, use `dotnet user-secrets`; never use production gateway credentials in local logs or source control. Keep `Auth__EnableDevelopmentOtp` unset or `false` in Production. Development OTP is a local-development response, not an SMS, and must not be enabled as a production delivery mechanism.

## 6. Deploy and verify the API

After configuring IIS and secrets:

1. Start/recycle the API application pool.
2. Review Windows Event Viewer (**Application**) and IIS logs if startup fails. Do not enable public detailed exception output.
3. From an external network, verify:

   ```text
   https://<api-host>/health/live
   https://<api-host>/health/ready
   ```

   `/health/live` confirms the process responds. `/health/ready` also checks SQL Server. Both must return HTTP 200 before publishing a mobile build.
4. Confirm the API responds over HTTPS with a valid public certificate; do not bypass certificate warnings or use a self-signed certificate on end-user devices.
5. Confirm an unauthenticated API request does not expose protected data. Keep detailed diagnostic endpoints and infrastructure error details private.
6. Test OTP delivery using an approved test account and the intended production SMS mode. Verify the provider's delivery status separately; an accepted HTTP request alone does not prove delivery to a handset.
7. Test Razorpay using provider-approved test credentials first. Verify order creation, native checkout, server-side signature/payment verification, receipt finalization, duplicate-submit handling, cancellation, and pending-order reconciliation. Only then enable live credentials.
8. Reconcile any existing pending orders before retrying payment. Do not treat a pending database row as proof that no money was collected.

The existing public domain was not passing these health checks at the last check. Do not build a release against it until the API is published at that origin and both health checks pass.

## 7. Build Android for Google Play

### Signing prerequisite

The Gradle release build requires an existing upload/release keystore supplied through:

- `ANDROID_KEYSTORE_PATH`
- `ANDROID_KEYSTORE_PASSWORD`
- `ANDROID_KEY_ALIAS`
- `ANDROID_KEY_PASSWORD`

The current environment did not have these values configured. **Do not create a replacement key if an app has already been signed or uploaded with an existing key.** Losing or replacing the key may prevent compatible updates. Store the keystore in the approved secure build storage and the passwords in a secret manager. For Play App Signing, retain and back up the upload key securely; Google signs distributed APKs with the Play app-signing key.

Do not commit the keystore, passwords, signing properties, or environment exports to Git. Avoid `setx` for passwords because it persists them in the user's environment. Configure secrets for a protected one-time CI job or secure local build session.

### Create a production Android App Bundle

After the API health checks pass and signing variables are available in the current build process:

```powershell
flutter pub get
flutter analyze
flutter test
flutter build appbundle --release --dart-define=API_BASE_URL=https://mandai.solapurcorporation.org
```

Use that exact URL only if IIS serves the API at the domain root and both health checks pass there. If IIS uses a dedicated API subdomain, replace it with that verified HTTPS origin.

The bundle is written to:

```text
build/app/outputs/bundle/release/app-release.aab
```

For direct managed testing outside Play, build a signed APK with the same production URL:

```powershell
flutter build apk --release --dart-define=API_BASE_URL=https://mandai.solapurcorporation.org
```

The APK is written to `build/app/outputs/flutter-apk/app-release.apk`. A debug APK is not a production deliverable. Never use a local URL, IP-only development host, or HTTP URL in a store build.

The application version is in `pubspec.yaml`, currently `1.0.0+1`. Increment the build number after `+` for every Play upload; set the user-visible version deliberately. Keep `applicationId` as `mandai.solapurcorporation.org` once the Play listing is created.

### Google Play Console

1. Use the organization's verified Google Play developer account.
2. Create the app listing using the fixed application ID and correct legal publisher identity.
3. Enroll in Play App Signing and follow the Console's upload-key steps.
4. Upload `app-release.aab` to the **Internal testing** track first. Add only approved testers.
5. Install from the Play testing link and verify login/OTP, role permissions, receipt creation, PDF/share, language, network recovery, and payment using test-mode credentials.
6. Complete the store listing, support contact, privacy policy URL, app access instructions, content rating, target audience, ads declaration, and Data safety form based on the app's actual behavior and all included SDKs.
7. Ensure screenshots and descriptions are accurate and do not claim unimplemented behavior such as Bluetooth thermal printing or an unverified payment flow.
8. Review pre-launch reports and crash/ANR diagnostics. Resolve release-blocking issues, then promote through closed/open testing as appropriate before production rollout.
9. Check Play Console's current target API level and policy requirements at submission time; these can change independently of this repository.

An AAB is uploaded to Play Console; it is not installed directly like an APK. Play generates device-appropriate APK splits for supported Android devices.

## 8. iOS and other device support

### iOS / iPadOS

iOS builds require macOS, Xcode, Apple Developer signing, and provisioning; they cannot be built or validated on this Windows machine.

On a maintained Mac with the iOS toolchain:

```bash
flutter pub get
flutter analyze
flutter test
flutter build ipa --release --dart-define=API_BASE_URL=https://mandai.solapurcorporation.org
```

Use the existing iOS bundle identifier and signing setup. Upload through the approved App Store Connect workflow, test with TestFlight on supported iPhones and iPads, and submit for App Review after validation. Do not disable App Transport Security or use HTTP for production.

### Device validation before general release

Test real devices, not only emulators:

- Android: at least one lower/mid-range supported phone, a current phone, and a tablet; supported Android versions; fresh install and upgrade install.
- iOS: supported iPhone sizes and an iPad on the supported iOS range.
- Portrait and landscape; small and large text; Marathi and English.
- Wi-Fi, mobile data, slow/intermittent network, offline recovery, expired session, and server maintenance.
- OTP delivery to a registered test account; rate-limit and expiry behavior.
- Role-restricted pages and market assignments using test users for each role.
- Receipt amounts, taxes, PDF content, payment success/failure/cancellation, and duplicate requests using approved test data and gateway test credentials.

No guide can guarantee zero errors on every device or network. A release is ready only after the deployed production API, signed app, test accounts, supported device matrix, and payment/SMS flows pass the checks above.

## 9. Common deployment failures

| Symptom | Likely checks |
|---|---|
| `Could not reach the Mandai server` or request timeout | Confirm the release contains the correct HTTPS `API_BASE_URL`, public DNS resolves, port 443 is reachable, TLS certificate is valid, and the API host returns health 200. ADB reverse and localhost apply only to development. |
| `/health/live` returns 404 | IIS may be serving another application, the API may be under a different host/path, or the deployment directory may not contain the API publish output. Verify the IIS binding and root path. |
| `/health/live` is 200 but `/health/ready` is not | Check SQL host routing, database name, TLS certificate, app-pool identity/permissions, and `ConnectionStrings__MandaiDb`. |
| API fails to start | Confirm .NET 10 Hosting Bundle, `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__MandaiDb`, and a `Jwt__SigningKey` of at least 32 UTF-8 bytes. Review server-side event logs without exposing secrets. |
| OTP is not received | In Development, the OTP is returned in the app response and is not sent by SMS. In Production, verify `Sms__Mode=Live`, ACL configuration, sender/template approval, provider response and delivery report. Never send live OTPs to unapproved test numbers. |
| Razorpay checkout does not open or order stays pending | Verify the provider order, app version/native SDK, server `Razorpay__KeyId`/`Razorpay__KeySecret`, and API verification logs. Reconcile the provider-side order before retrying. |
| Release build refuses to sign | Configure the four required signing variables and confirm the keystore file exists. Do not bypass the release-signing guard or use the debug key. |
| App installs but cannot update | Check application ID and signing lineage. Updates must use the same Play app listing and authorized signing/upload-key process. |

## 10. Credential and release checklist

- [ ] Production secrets are configured only for the API server and are access-controlled.
- [ ] `ASPNETCORE_ENVIRONMENT=Production`; development OTP is disabled/unset.
- [ ] `Sms__Mode=Live` only when ACL settings and delivery have been verified.
- [ ] Razorpay test flow and server-side verification pass before live credentials are enabled.
- [ ] Existing pending payment orders are reconciled before any retry.
- [ ] SQL access is least-privilege, encrypted, backed up, and validated with `/health/ready`.
- [ ] API is reachable on the verified HTTPS host; `/health/live` and `/health/ready` both return HTTP 200.
- [ ] Flutter release uses exactly that HTTPS API origin; no local URL or secrets are embedded.
- [ ] Existing Android keystore is securely available and release signing verifies.
- [ ] Flutter tests/analyzer pass; signed package passes physical-device and Play internal testing.
- [ ] Privacy policy, Data safety, store content, and current Google Play policies are complete.
- [ ] iOS signing and TestFlight/App Store testing are completed on macOS if iOS release is in scope.
