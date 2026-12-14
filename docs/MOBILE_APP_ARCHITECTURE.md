# Mobile App Architecture

## Implemented architecture

- Flutter Material 3 application organized into feature modules.
- The supplied SMC seal is the centered Flutter splash image and is configured
  for Android legacy/Android 12+ launch and the iOS launch image set. It is
  also configured as the Android and iOS application launcher icon.
- The logo scales from the shortest available layout dimension and has widget
  coverage at phone portrait, phone landscape, and tablet sizes.
- Riverpod, GoRouter, Dio, secure storage, English/Marathi localization
  infrastructure, and a responsive bottom-navigation/navigation-rail shell.
- Android/iOS client code and an ASP.NET Core 10 ADO.NET API are in this
  workspace. The API is a server-side integration layer over the existing
  SQL Server schema, not a Flutter database connection.

## Boundaries and gaps

- API access and client flows exist for auth, dashboard, markets, customers,
  receipts, payments, reports, audit, and profile. Masters currently expose
  read-only endpoints only; see `IMPLEMENTATION_STATUS.md`.
- Business rules and authorization remain server-side. Flutter must never
  connect to SQL Server or store ACL/Razorpay/database secrets.
- Production database compatibility and live provider integrations are not
  verified. No production schema change is authorized or included.
- English/Marathi selection exists, but localization coverage is incomplete.
- ICICI POS is a documented future integration only; device details are
  unknown and no platform assumptions have been made.

## Platform validation

The current host is Windows. Flutter analysis, tests and Android debug build
have passed. iOS compilation requires macOS and Xcode; it has not been claimed
or verified. The supplied project supports iOS portrait and landscape
orientations.
