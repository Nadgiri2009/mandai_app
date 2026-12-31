# Mandai Mobile Project Documentation

This is the single maintained Markdown document for this project. Keep future
analysis, workflow notes, progress, test results, and build records under a
date heading (`YYYY-MM-DD`). Do not create additional Markdown documentation
files in `docs`.

## 2026-12-15 — Project Analysis, Implementation, and Verification

### Project Overview and Requirements

The project is an incremental Flutter Android/iOS client and ASP.NET Core API
for the existing Mandai system. The Web Forms source repository
(`https://github.com/Nadgiri2009/mandai_1.git`, locally inspected at
`C:\Users\16507\Downloads\mandai aspx`) is authoritative for legacy business
behavior and remains read-only. The target workspace is `mandai_app`.

Core constraints and decisions:

- Do not modify the reference checkout, production SQL schema, or production
  data. Do not commit or push without approval.
- SQL Server remains the system of record. Flutter never connects directly to
  SQL Server; API persistence uses parameterized ADO.NET.
- Do not invent prices, receipt/property identifiers, role grants, or customer
  records. Keep credentials and provider secrets out of Flutter and source
  control.
- Preserve financial, audit, customer, property, employee, and assignment
  history. Use non-destructive deactivation/soft deletion where supported;
  reject deletion where the schema has no safe deactivation mechanism.
- Use the current installed toolchains. Observed versions: Flutter 3.50.3,
  Dart 3.14.3, .NET SDK 11.0.101; API target framework is `net10.0`.
- Responsive design targets phones/tablets and portrait/landscape, English and
  Marathi. No official logo is fabricated.

### Analysis and Findings

#### Source review and evidence limits

Read-only review covered the principal source workflows and database schema:

- `Login.aspx` / `Login.aspx.cs`, `Security.cs`
- `Dashboard.aspx` / `Dashboard.aspx.cs`
- `NewReceipt.aspx` / `NewReceipt.aspx.cs`
- `Receipts.aspx` / `Receipts.aspx.cs`
- `ReceiptDetail.aspx` / `ReceiptDetail.aspx.cs`
- `ReceiptPdf.aspx.cs`, `ReceiptPdfGenerator.cs`
- `Customers.aspx.cs`
- `Masters.aspx` / `Masters.aspx.cs`
- `AuditLogs.aspx` / `AuditLogs.aspx.cs`
- `Reports.aspx.cs`, `AuditLogger.cs`, `ReceiptSmsService.cs`,
  `Integrations.cs`, `Database.cs`
- Primary markup/styles and `database/schema.sql`

Designer-generated files, binary assets, deployment secrets, and every
presentation/deployment file were not exhaustively reviewed. This is not a
claim that every reference file or every workflow has been fully audited.
Unknown rules remain explicitly marked as unverified. The reference worktree
was clean and was not modified.

#### Connected database snapshot (read-only)

- Requested SQL Server: `localhost\SQLEXPRESS02`; connected instance reported
  as `LENOVO\SQLEXPRESS02`.
- Database: `MandaiSystemDb`; connection uses Windows integrated
  authentication.
- Read-only inspection found 10 active markets.
- Current active roles and active permission counts: Admin (0), Auditor (0),
  Employee (0), Market Officer (10), Market Supervisor (0), SuperAdmin (15).
  These are observations, not constants. The API has a specific Admin
  `Master.*` permission exception.
- Designated administrator was observed active as SuperAdmin with 15 active
  permissions and no active market assignments.
- No effective OTA/Gale fixed amount or RateCard was found for active markets.
  Configured OTA/Gale Parvana fee: ₹10.00.
- Pheri Parvana configured base: ₹4,100.00; CGST and SGST: ₹450.00 each.
- `Receipts.PropertyId` and `PropertyDetails.OtaGaleNo` are non-null. A UI-only
  removal of the Gale identifier would break the current receipt/property
  relationship; no synthetic property identifier is generated.
- `AuditLogs` includes before/after JSON but no `MarketId`; historical market
  attribution cannot be safely inferred for every row.
- No data, schema, or migration was changed.

The reference schema defines `EmployeeMarketAssignment` with `Id`, `UserId`,
`MarketId`, `AssignedFrom`, and nullable `AssignedTo`. The connected target
database was separately inspected read-only and has additional `IsPrimary`,
`IsActive`, `CreatedAt`, and `UpdatedAt` columns. The assignment editor uses
the connected database's existing columns; do not assume the reference schema
and deployed database are identical.

### Business Workflows, Fields, and Validations

#### Authentication and session

1. User enters a registered mobile and requests a one-time password.
2. Mobile digits are normalized; optional leading country code `91` is
   removed; exactly 10 digits are required.
3. OTP has six digits, expires after five minutes, and allows at most three
   attempts. Rate limits observed in the source: 60-second cooldown, three
   requests per mobile per 15 minutes, and ten per IP per hour.
4. Server checks the user is active, consumes successful OTP once, records
   login history/last login, and issues tokens.
5. Mobile stores tokens in secure storage, restores/refreshes a session, and
   clears tokens on logout.

#### Common receipt fields and access

- Employee is derived from the signed-in session and is not user-selectable.
- Market and receipt type are database-backed, active values.
- Market Officers are scoped to active, unexpired assignments. Employees may
  select active markets, but their dashboard and receipt-list data is scoped
  to receipts they issued. Do not incorrectly require Employee market
  assignments.
- Customer name and normalized 10-digit mobile are required. Receipt creation
  matches or creates a customer by mobile and updates the matched name.
- OTA/Gale property number is required and resolved by market plus number.
- Base amount must be positive; payment mode is Cash or Razorpay.
- Server pricing and authorization are authoritative; preview values from the
  client do not authorize a receipt.

#### OTA and Gale

Pricing precedence:

1. `ReceiptTypes.FixedBaseAmount`.
2. Latest currently effective market/type `RateCard`.
3. Admin, SuperAdmin, and Market Officer may enter a manual base amount. The
   server still validates the active account and assigned market, and computes
   the applicable taxes and fee. This also permits an authorized manual amount
   when a fixed amount or RateCard exists.

For OTA/Gale, CGST and SGST are each 9% of base, rounded to two decimals;
source uses .NET `Math.Round` behavior (`MidpointRounding.ToEven`). Fee comes
from `OtaGaleParvanaConfiguration.ConfigurationId = 1`. Total is:

`Base + CGST + SGST + configured Parvana fee`

When no base/rate exists, the authorized form keeps the amount empty and
editable, shows the live fee and separate component preview, and blocks payment
until the API returns a valid quote. Manual OTA/Gale pricing is available to
Admin, SuperAdmin, and Market Officer; other roles cannot enter a manual amount.
No arbitrary price is inserted. Market/type changes clear stale pricing and
property state. The API revalidates the amount for quote, cash creation, and
Razorpay order creation.

The reference requires the property identifier for Gale as well as OTA, and
the schema requires `PropertyId`. The previous request to hide the Gale field
is therefore not implemented for new receipts without a safe approved domain
and schema rule.

#### Pheri Parvana

Pheri is a separate identity-restricted workflow, not a role grant. The API
checks the configured designated active identity; SuperAdmin status alone
does not bypass it. Protected configuration keys are
`Access:PheriMobileNumber` and `Access:PheriFullName`; values do not belong in
Flutter or documentation.

Fields/rules:

- Applicant name/mobile, address (up to 500 characters), business type (up to
  150), validity start date, and particulars (up to 300; source form default
  is “Feri Parvana Fee”).
- Validity end is derived from the financial-year end (March 31).
- Receipt detail and permit are persisted in the existing receipt transaction.
- If no fixed base exists, source defaults are ₹4,100 base and ₹450 each for
  CGST/SGST. When configured fixed pricing exists, its fixed taxes are
  required. An authorized Admin override records the source's
  `"Admin override"` reason.
- No OTA/Gale Parvana fee applies. The receipt/PDF includes source notice and
  hours. No separate source-backed renewal workflow was found.

#### Receipts, payments, reports, and audit

- Receipt search/list source filters include employee, date range, text
  (receipt/customer/market/employee), payment mode, and status. Dates parse as
  `yyyy-MM-dd`; end date is exclusive next day; sort columns are allow-listed;
  legacy page size is 10.
- Cash receipt is finalized server-side after validation and pricing.
- Razorpay order is created server-side. Client success is not trusted;
  signature/order/amount must verify before finalization.
- Receipt list/detail/PDF, authorized void and soft delete, and SMS resend API
  paths exist. Financial history is retained; no physical financial delete is
  allowed.
- Reports use paid receipts, date/market/employee grouping and tax/fee
  summaries. Exact source SQL equivalence, all filters, and exports still need
  verification.
- Audit source has actor snapshots, module/page, entity, description,
  success/failure, reason, IP/device fields where present, and before/after
  JSON. Logs are append-only. Source filters include employee/module/action/
  date/success; the target still lacks market attribution and PDF/Excel
  export.

#### Customer, market, employee, and master fields

- Customer search source supports name, mobile, email, OTA/Gale number,
  market, and receipt number, with property/receipt history. Customer schema
  has `CustomerId`, unique 10-character mobile, required 150-character full
  name, optional 150-character email, and `CreatedAt`. There is no active
  flag. Admin create/update is supported; deletion is refused while property
  or receipt rows reference the customer.
- Market fields: required code (max 10; uppercased), required English name
  (max 150), optional Marathi name (150), address (300), ward (50), active
  status. Mobile uses deactivation to preserve references.
- Employee fields: 10-digit mobile, required name (150), optional email (150),
  active role. Employee serial is allocated server-side. The legacy master
  has no explicit physical delete; mobile offers reversible activation.
- Employee market assignment editor validates unique positive market IDs,
  active markets, and exactly one primary when a nonempty set is submitted.
  Removed links are ended/inactivated, not erased; assignment changes and
  before/after state are audited transactionally.
- Receipt type source includes type name and fixed base/CGST/SGST. GST
  configuration contains market/global scope, CGST/SGST, fee, and effective
  date; source overlap/end-date behavior is not established. OTA/Gale fee
  changes use fee history and audit in one transaction; unchanged fee adds no
  history row.

### Role and Permission Matrix

| Capability | SuperAdmin | Admin | Market Officer | Employee | Auditor / Market Supervisor |
|---|---|---|---|---|---|
| Market lookup | Broad | Broad | Active assignments | All active markets | Not verified |
| Dashboard/receipt scope | Broad, still subject to receipt-type access | Permission-scoped | Assigned market scope | Own receipts for dashboard/list | Not verified |
| OTA/Gale receipt | Active market and permission | Active market and permission | Assigned active market | Active market, existing receipt permission | No write verified |
| Manual OTA/Gale base | Allowed | Same | Allowed within assigned market | No | No |
| Pheri | Designated identity only | Same | Same | Same | Same |
| Market/employee/customer management | Admin master policy | Admin master policy | No | No | No |
| Employee market assignments | Admin master policy | Admin master policy | No | No | No |
| Audit read | API allows Admin/SuperAdmin | API allows Admin/SuperAdmin | Not exposed | Not exposed | Not verified |

Flutter navigation visibility is not the security boundary. Every protected
write and data scope must be enforced server-side. Auditor and Market
Supervisor behavior remains unverified; do not infer scope or read-only access
from role names or permission counts.

### Architecture, Design, and API

#### Application architecture

- Flutter/Dart, Material 3, Riverpod, GoRouter, Dio, Flutter Secure Storage,
  English/Marathi resources, feature-based code under `lib/features`.
- ASP.NET Core Web API, controller routing, JWT authentication, OpenAPI.
- Parameterized ADO.NET against SQL Server. No EF Core or direct mobile SQL
  connection.
- Android debug target; iOS requires macOS/Xcode. Responsive layout and
  scrollable forms are present; device matrix/accessibility remains unverified.
- Source palette: reference gradient `#A34A84` to `#3B0D50`, background
  `#EDF3F6`. App theme now uses these purple/rose/background colors. Existing
  approved SMC logo asset is used; no logo was fabricated.

#### API route contract

All routes below are under `/api/v1`; authenticated bearer token required
unless noted.

| Area | Routes / behavior |
|---|---|
| Authentication | `POST /auth/request-otp`, `/auth/verify-otp`, `/auth/refresh`, `/auth/logout` |
| Identity/lookups | `GET /users/me`, `/permissions`, `/markets`, `/receipt-types` |
| Dashboard/customer reads | `GET /dashboard`, `/customers`, `/customers/{id}` |
| Receipt | `POST /receipts/quote`, `GET /receipts`, `POST /receipts`, `GET /receipts/{id}`, `GET /receipts/{id}/pdf`, token-protected `GET /receipt-download?token=...`, `POST /receipts/{id}/void`, `DELETE /receipts/{id}` |
| SMS | `POST /receipts/{id}/sms/resend` (authorized paid receipt) |
| Reports/audit | `GET /reports`, `GET /audit-logs` |
| Payments | `POST /payments/orders`, `/payments/verify` |
| Market admin | `GET/POST /masters/markets`, `GET/PUT /masters/markets/{marketId}`, `POST /masters/markets/{marketId}/deactivate` |
| Customer admin | `GET /masters/customers?query=&page=1&pageSize=50`, `GET/PUT/DELETE /masters/customers/{customerId}`, `POST /masters/customers` |
| Employee admin | `GET /masters/employees`, `/masters/employees/search`, `/masters/employees/{employeeId}`; `POST` create/activate/deactivate; `PUT` update |
| Employee assignments | `GET/PUT /masters/employees/{employeeId}/markets` |
| Other masters | Receipt types, GST configurations, business/education types, account heads, and roles are currently read-only. No RateCard editor/API exists. |

Customer creation returns `201` with a resource location; duplicate mobile
returns conflict. Customer delete returns `409` if properties/receipts refer
to the customer. Employee create/update validates mobile/name/active role,
rejects duplicate mobile and audits transactionally. Market mutations validate
and audit transactionally. Assignment replacement returns the complete
assignment state and keeps closed rows.

### Database and API Constraints

- Existing tables include Users, Roles, Permissions, RolePermissions, Markets,
  EmployeeMarketAssignment, Customers, PropertyDetails, ReceiptTypes,
  RateCard, GSTConfiguration, OtaGaleParvanaConfiguration,
  OtaGaleParvanaFeeHistory, Receipts, ReceiptDetails, FeriParvanaPermits,
  AuditLogs, LoginHistory, OtpRequests, and payment records.
- `Receipts.PropertyId` is non-null and references PropertyDetails.
  `PropertyDetails.OtaGaleNo` is non-null and unique per market.
- The database lacks `ReceiptDownloadTokens`, `ReceiptSmsNotifications`, and
  `MobileApiIdempotencyRequests`. Migrations
  `database/migrations/20261215_mobile_api_support.sql` and
  `database/migrations/20261215_receipt_request_idempotency.sql` were initially
  unapplied. Endpoints that depend on these tables must not be deployed until
  the migrations are reviewed and applied to an explicitly approved database.
  Do not apply them to production without database-specific user authorization;
  the later approved status is recorded under the 2026-12-16 updates.
- Cash and Razorpay order paths require per-user/per-operation
  `Idempotency-Key`, request hash and response replay. A repeated key with a
  changed payload conflicts; active request claims prevent duplicate provider
  orders.
- Customer, employee, market, property, receipt, permit, audit and assignment
  relationships must be preserved. No production schema migration or data
  write was performed.
- Current database has no active OTA/Gale rate. Do not seed one. Any overlap
  rule/effective-date writer needs source/business-owner confirmation.
- Audit market attribution cannot be reconstructed for historical rows where
  no reliable market relationship exists. Any future schema work needs
  explicit approval.

### Gateway and Development Configuration

- `api/Mandai.Api/appsettings.Development.json` points to
  `localhost\SQLEXPRESS02` / `MandaiSystemDb`, enables
  `Auth:EnableDevelopmentOtp`, and sets `Sms:Mode` to `LogOnly`.
- Development OTP is generated by the server, not hardcoded in Flutter, and
  returned only to loopback callers while hosting environment is Development.
  Do not expose this development API publicly.
- OTP and receipt SMS use the ACL integration. OTP settings were aligned to
  the shared `Sms:Acl:AppId`, `Sms:Acl:UserId`, `Sms:Acl:Password`,
  `Sms:Acl:Sender`, and `Sms:Acl:DltTemplateId` configuration names.
  Production/live delivery also requires `Sms:Mode=Live`. Receipt SMS links
  additionally require an HTTPS `Receipts:PublicBaseUrl` and valid
  `Receipts:DownloadLinkExpiryDays`.
- Live SMS was not sent; provider credentials/delivery were not verified.
  Local mode remains `LogOnly` to avoid unsolicited messages.
- Razorpay uses `Razorpay:KeyId` and `Razorpay:KeySecret`. The local API
  user-secrets store currently contains a Test Mode key pair; the provider
  accepted order creation and a read-only status check. No payment attempt or
  capture occurred. The API returns only the key ID to Flutter; keep the secret
  server-side and out of source control and documentation.
- Local API launch address is `http://127.0.0.1:5045`; OpenAPI responded HTTP
  200 after the latest build. On a USB-connected Android phone, use
  `adb reverse tcp:5045 tcp:5045` for local loopback testing. Android debug
  builds now default to `http://127.0.0.1:5045` so that reverse mapping works
  on physical devices; Android emulators must set
  `--dart-define=API_BASE_URL=http://10.0.2.2:5045`.

### Changes and Modifications

- Corrected OTA/Gale manual pricing: quote, cash, and Razorpay paths share
  server-side fixed-base/RateCard/manual-role resolution; live fee and 9%+9%
  GST are authoritative. Form now shows separate base, taxes, fee, and total,
  including a non-authoritative manual preview if no rate exists.
- Authorized Market Officers can now manually enter OTA/Gale base amounts when
  creating receipts. The API validates the active role and market for quote,
  cash, and Razorpay flows; Pheri Parvana pricing and access are unchanged.
- Restored required OTA/Gale property number rather than synthesizing a
  placeholder. Pheri remains a separate authorization/price path.
- Added Admin/SuperAdmin market create/update/deactivate UI and audited API.
- Added employee directory/search/create/update/reversible activation via
  More, with blank query loading the directory.
- Added customer Admin/SuperAdmin list/create/update and safe deletion via
  More; blank query returns all customer rows. The schema has no customer
  active flag, so no unsupported deactivation migration was added.
- Added employee-market assignment editor/API using the connected database's
  existing assignment table; removed rows are closed and preserved, primary
  assignment is validated, and writes are audited transactionally.
- Updated mobile receipt print/share to retrieve the source Web Forms PDF,
  preserving its official layout and verification QR. The API requires
  `LegacyReceipts:PublicBaseUrl` to be configured with the HTTPS Web Forms URL.
- Changed app theme to the source purple/rose palette and repaired a splash
  reference to the removed `brandBlue` property.
- Aligned OTP ACL configuration key names with receipt-SMS ACL configuration.
- No source-repository files, production schema, or provider credentials were
  modified.

### Bug Fixes and Resolutions

- OTA/Gale UI previously hid the amount breakdown when no rate was configured
  and rejected administrator manual entry. API now gives an authorized
  manual-entry state, the UI shows separate preview rows, and payments remain
  blocked until server confirmation.
- Manual prices remain server-authorized/recalculated; roles outside the
  authorized Admin/SuperAdmin/Market Officer set stay read-only when pricing
  is not configured. Market Officers remain limited to assigned markets.
- Flutter static analysis caught a splash use of removed `AppTheme.brandBlue`;
  updated it to `AppTheme.brandPurple`.
- AppInspector reported `Runtime.evaluate` “Cannot find context with specified
  id” after Flutter hot restart. Diagnosis: stale Chrome/Dart DevTools
  execution context, not an app business-logic failure; reconnect/reload the
  debugging context after hot restart.

### Testing and Verification

Latest verified run:

- `flutter analyze` — passed, no issues.
- `flutter test` — 27 passed. Covers receipt form/pricing at widths 320, 360,
  390, 430, 600, 768, and 1024; manual OTA/Gale conditions; market and
  employee/customer blank search; employee assignment selection; dashboard
  navigation; PDF data. Existing PDF test emits Helvetica Unicode-support
  warning; Marathi PDF rendering is not certified.
- `dotnet test api\Mandai.Api.Tests\Mandai.Api.Tests.csproj --no-restore` —
  52 passed. Includes pricing/idempotency helpers, access/employee/customer
  request-contract tests. No SQL-backed CRUD integration tests.
- `git diff --check` — passed.

## 2026-12-22 — Latest Web Receipt Synchronization (In Progress)

### Repository Baselines

- Source repository: `Nadgiri2009/mandai_1`, default branch `main`,
  source commit `e1febe0638ca43515690d27137288e5fc21f81f2`.
- Target repository: `Nadgiri2009/mandai_app`, target `main` baseline
  `f1474ea78e5359a57218eb4a949e6ae0a95a141b`.
- Work is on `integration/mandai-latest-source-sync`. Existing local edits to
  `.vscode/launch.json`, `.vscode/tasks.json`, `lib/core/config/api_config.dart`,
  and `scripts/prepare-android-dev.ps1` are preserved and excluded from this
  integration change.

### Source-to-Mobile Comparison

| Area | Latest web source | Target mobile/API | Status |
|---|---|---|---|
| Authentication | Development OTP, registered mobile, role-scoped access | Existing OTP/session flow retained; no authentication or gateway changes | Preserved; not re-tested end-to-end |
| Dashboard | Existing dashboard and collection calculations | Existing mobile dashboard/API unchanged | Not synchronized in this pass |
| Master management | Peth, Zone, Gale/Ota customer mappings, plus existing masters and workbook workflows | Active Peth/Zone read APIs and receipt selectors | Peth/Zone selection synchronized; master CRUD and Excel import/export remain web-only |
| Customer lookup | PTN-first lookup; type-aware mappings; Marathi name and available mobile/property details | Authenticated PTN lookup API; Flutter fills mapped fields and rejects ambiguous mappings | Implemented for receipt creation |
| Receipt creation | Market, receipt type, required Peth, optional Zone, type-specific fields | Matching field order/validation; Peth required and Zone optional | Implemented |
| Financial summary | Previous amount, amount paid, outstanding, current amount, total payable | Quote/detail/PDF models and receipt form expose the same summary; server calculates amounts | Implemented for quote and receipt persistence |
| Payments | Existing full-payment modes and receipt confirmation | Existing cash/Razorpay flows retained; prior outstanding included in payable amount | Updated calculation; no live payment run |
| Reports/history | Existing web reports and receipt history | Existing reports retained; receipt detail includes Peth/Zone and settlement values | Detail updated; report/dashboard aggregation not synchronized |
| Localization/layout | Latest labels and responsive web layout | English/Marathi labels; vertically scrollable mobile form | Updated; device-specific manual checks pending |

### Implementation and Data Dependencies

- Added authenticated API reads for active Peth/Zone lists and PTN lookup.
  PTN lookup uses `GaleOtaCustomerMaster`, `MandaiCustomerIdentity`,
  `GaleOtaRecords`, `PropertyDetails`, and `Customers` mappings. Marathi name
  parts are joined after trimming empty values to match the web workflow.
- Receipt requests validate active Peth and optional active Zone; saved receipt
  and settlement records carry the selected masters and financial snapshot.
  Receipt details and generated PDFs include Peth, Zone, previous outstanding,
  current amount, and total payable where the schema provides them.
- Flutter presents PTN first, retrieves customer data after PTN entry, prefers
  the property mapping returned by the source query, avoids autofill when
  mappings are ambiguous, and displays the bottom financial summary.
- The source schema must already contain the Peth/Zone and settlement columns
  and customer identity tables. The API does not apply schema changes or
  migrations. PTN is not stored on a receipt because the existing schema has no
  receipt PTN column.
- The read-only smoke check used only
  `MandaiSystemDb_Verification_20261222` on `localhost\SQLEXPRESS02`: 56 active
  Peth rows, 1 active Zone row, and 217 active Gale/Ota customer-master rows.
  API `/health/ready` returned `Healthy`; an unauthenticated Peth request
  returned 401. No receipt/customer record was written or retrieved, no OTP
  was requested, and no SMS or payment provider call was made.
- The local API smoke process used `Sms:Mode=LogOnly`, empty Razorpay settings,
  and a temporary signing key. Do not point this build at the live
  `MandaiSystemDb` for test writes.

### Files Changed by This Integration

- API: `ApiController.cs`, `PaymentsController.cs`, `Contracts.cs`,
  `Program.cs`, new `ReceiptFinancialSummaryService.cs`.
- Flutter: receipt and customer repositories/providers, receipt create/detail
  screens, PDF generator, English/Marathi localization and generated localizations.
- Tests: receipt creation tests and the customer management test fake.
- API contract documentation: `api/Mandai.Api/README.md`.
- Pre-existing local configuration edits remain unstaged and are not part of
  this integration.

### Verification and Remaining Work

- `flutter test test\features\receipts\receipt_create_screen_test.dart` —
  passed, including PTN autofill, ambiguous mapping, payload, and payment UI cases.
- `flutter test` — passed, 35 tests. PDF tests still report that built-in
  Helvetica fonts do not support Unicode; Marathi PDF font embedding is unresolved.
- `flutter analyze` — passed with no issues.
- `dotnet build api\Mandai.Api\Mandai.Api.csproj --no-restore` — passed with
  zero warnings and errors after stopping the local API smoke process.
- `dotnet test api\Mandai.Api.Tests\Mandai.Api.Tests.csproj --no-restore` —
  passed, 58 tests.
- `flutter build apk --debug --no-pub` — passed. Release APK was not attempted:
  no secure release keystore variables are configured. The existing Gradle
  guard correctly blocks unsigned release builds.
- iOS build, device/tablet testing, and authenticated end-to-end receipt tests
  remain pending. This Windows environment cannot build iOS.
- Mobile master CRUD and Excel import/export, additional source master screens,
  dashboard/report settlement semantics, and partial-payment behavior have not
  been implemented. Partial payments were not confirmed in the inspected web
  workflow and have not been independently invented.
- GitHub CLI reported no authenticated account, so no remote push or pull
  request can be created until the repository owner signs in. Remote branches
  and default-branch history have not been changed.
- APK ZIP contains `AndroidManifest.xml`; `apkanalyzer` metadata inspection
  succeeded; `apksigner verify --verbose` passed with one v2 signer.
- OpenAPI loaded and listed customer/employee-assignment routes.
- SQL metadata/configuration access was read-only; no receipt or admin
  mutation was sent.

Historical intermediate test checkpoints (superseded by the latest counts):
the receipt correction run recorded 18 Flutter and 37 API tests; a later
checkpoint recorded 25 Flutter and 47 API tests.

Not verified: authenticated end-to-end app login/OTP, live SMS, Razorpay
transaction, receipt write, DB CRUD/assignment mutation, reconciliation,
physical Android install/launch, iOS build, full role-route matrix, and
complete source-to-report SQL parity.

### Build and Deployment Updates

Previously verified debug APK (before production application-ID update):

- Command: `flutter build apk --debug --dart-define=API_BASE_URL=http://127.0.0.1:5045`
- File: `build/app/outputs/flutter-apk/app-debug.apk`
- Size: 276,749,537 bytes (263.9 MiB)
- SHA-256: `9B36B4E1233B648FE3CBE3E65DD1FC638EC42AAE041916A23BC36329413048CD`
- Package/version: `com.example.mandai`, `1.0.0` (version code 1)
- Minimum/target Android SDK: 24 / 36; internet permission present.
- Debug signing only; one v2 signature verified. Release Gradle config still
  uses debug signing and must not be treated as release-ready.
- No Android device was attached; installation/launch/login was not performed.
- iOS was not built; this Windows host has no macOS/Xcode.
- Manual install after device connection: copy APK to the phone and open it,
  or run `adb install -r "build/app/outputs/flutter-apk/app-debug.apk"`.

### Pending Tasks and Known Issues

1. Provision an approved disposable SQL Server database, review/apply only
   necessary migrations there, and add API integration coverage for login,
   roles, customer/employee/market/assignment CRUD, audit, receipt creation,
   pricing, idempotency and concurrent submissions.
2. Complete Admin master management for RateCard, GST, receipt types,
   OTA/Gale fee/history and other source-confirmed masters; preserve
   effective-date/history semantics.
3. Complete audit filters/exports. Market attribution is not available for
   every historical log row.
4. Compare dashboard/report aggregates and source filters/status semantics
   against reference SQL on deterministic test data; add authorized PDF/Excel
   exports where required.
5. Configure and test ACL/Razorpay only with approved test credentials in
   secure storage. Add initial paid-receipt SMS and delivery history without
   making SMS delivery a prerequisite for a paid receipt.
6. Define payment cancellation, pending recovery and reconciliation behavior;
   no reconciliation worker is implemented.
7. Complete Marathi copy/font support for PDFs, accessibility review, and
   phone/tablet/orientation test matrix. Bluetooth thermal printing is not
   implemented; current printing uses platform print/share.
8. Test APK on an authorized Android phone and build/test iOS on macOS/Xcode.
   Confirm production application ID, HTTPS API endpoint and release signing
   before release.
9. No source-backed Pheri renewal workflow has been established; do not
   invent renewal behavior.
10. A full fresh line-by-line reread of every original source page remains
    outstanding. Do not mark the system complete until source parity and
    integration evidence exist.

### Principal Files and Reference Inventory

Reference source files reviewed include:
`Login.aspx.cs`, `Security.cs`, `Dashboard.aspx.cs`, `NewReceipt.aspx.cs`,
`Receipts.aspx.cs`, `ReceiptDetail.aspx.cs`, `ReceiptPdf.aspx.cs`,
`ReceiptPdfGenerator.cs`, `Customers.aspx.cs`, `Masters.aspx.cs`,
`AuditLogs.aspx.cs`, `Reports.aspx.cs`, `AuditLogger.cs`,
`ReceiptSmsService.cs`, `Integrations.cs`, `Database.cs`, primary markup,
`Styles/site.css`, and `database/schema.sql`. The reference checkout remains
read-only.

Target paths materially represented in the prior status reports:

- Flutter shell/state/theme: `lib/app/providers.dart`,
  `lib/app/router/app_router.dart`, `lib/app/theme/app_theme.dart`.
- Feature UI/data: `lib/features/auth`, `dashboard`, `receipts`, `customers`,
  `employees`, `markets`, `reports`, `audit_logs`, and `profile`.
- API: `api/Mandai.Api/Controllers/ApiController.cs`,
  `AuthController.cs`, `MastersController.cs`, `PaymentsController.cs`;
  `Models/Contracts.cs`; `Services/AccessService.cs`, `OtpService.cs`,
  `ReceiptPricing.cs`, `OtaGalePricingService.cs`; settings and
  `Mandai.Api.http`.
- Tests: Flutter `test/features/receipts`,
  `test/features/customers/customer_management_screen_test.dart`,
  `test/features/employees/employee_management_screen_test.dart`,
  market/profile tests; API tests include pricing, idempotency, access, and
  employee/customer request contracts.

The status and comparisons above are evidence-based snapshots. For future
updates, add a new date below and update the latest status rather than creating
another file.

## 2026-12-16 — Documentation Consolidation

### Changes and Modifications

- Inspected all 25 Markdown files previously present in `docs`.
- Consolidated the distinct system analysis, business workflows, field rules,
  architecture, routes, role matrix, database findings, implementation
  history, tests, build details, and unresolved tasks into this file.
- Reconciled stale snapshots in favor of the latest verified state
  (28 Flutter tests, 52 API tests; customer management and employee-market
  assignment editing exist but lack SQL-backed mutation tests).
- No application source, API configuration, database file, migration, or
  existing runtime functionality was changed as part of this documentation
  consolidation.

### Features and Modules Implemented

- Market administration now presents markets as a compact, single-column list
  rather than a grid of cards. Each row shows the market name, code, optional
  ward/address and inactive state; edit and active-market deactivation actions
  remain accessible through labeled action icons.
- Added widget coverage that checks list-row content, absence of market cards,
  and visibility of the edit/deactivate actions.

### Verification

- The original 25 Markdown documents were reviewed and their distinct
  requirements, findings, routes, fields, validations, test/build evidence,
  implementation details and remaining blockers were consolidated above.
- Removed the 25 superseded Markdown reports after consolidating their
  relevant information. The `docs` directory now contains only
  `PROJECT_DOCUMENTATION.md`.
- Market-list widget test:
  `flutter test test/features/markets/market_management_screen_test.dart` —
  passed (2 tests).
- Full Flutter suite: `flutter test` — passed (28 tests). Existing PDF tests
  still warn that the built-in Helvetica fonts do not support Unicode.
- `flutter analyze` — passed with no issues.
- `git diff --check` — passed.
- The API suite was not rerun for this UI-only change; its latest recorded
  result remains 52 passing tests.

### Production Readiness Work

#### Changes and Modifications

- Removed the implicit localhost SQL Server connection from base
  `appsettings.json`; the API now requires `ConnectionStrings__MandaiDb` from
  environment configuration or a secret provider at startup. The explicit
  local development connection remains in `appsettings.Development.json`.
- Added anonymous `/health/live` and `/health/ready` endpoints. Liveness
  reports process responsiveness; readiness executes a non-mutating `SELECT
  1` against the configured SQL Server and reports unhealthy on SQL errors.
- Set Android and iOS app bundle identifiers to the user-approved
  `mandai.solapurcorporation.org`; updated the Android Kotlin package path.
- Replaced Android release's debug-key fallback with release signing supplied
  through secure build environment variables. A release build now fails
  explicitly if the keystore or signing values are absent.
- Added `/android/build/` to `.gitignore` so Gradle reports/intermediates do
  not appear as untracked deliverables.
- No migration, database write, production secret, or provider transaction
  was performed.
- `dotnet test api\Mandai.Api.Tests\Mandai.Api.Tests.csproj --no-restore` —
  passed all 52 tests and compiled the API.
- `flutter build apk --debug --dart-define=API_BASE_URL=http://127.0.0.1:5045`
  — passed with package `mandai.solapurcorporation.org`. APK:
  `build/app/outputs/flutter-apk/app-debug.apk`, 179,118,082 bytes,
  SHA-256 `B5482DA0BB8D4BB93D5157C626044492AAA872E881D630C7D0BE8401D851DFC8`.
  Android package metadata and v2 debug signature verified.
- A release build without release signing environment variables failed at the
  new explicit preflight, as intended. A signed release has not been built.
- Both `appsettings.json` and `appsettings.Development.json` parse as valid
  JSON; `git diff --check` passed.

#### Pending Deployment Dependencies

- Production deployment must inject the SQL connection, JWT signing key,
  HTTPS/API endpoint, ACL SMS settings, Razorpay settings, and Pheri identity
  through the deployment's secret/configuration provider. Do not copy
  development settings or send credentials in chat.
- The user selected the Android/iOS application identifier
  `mandai.solapurcorporation.org`. Android release signing now requires
  `ANDROID_KEYSTORE_PATH`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`,
  and `ANDROID_KEY_PASSWORD` from the secure build environment and no longer
  falls back to the debug key. Supply an absolute keystore path.
- The user confirmed `MandaiSystemDb` is not disposable. No migration or
  write may be run against it; an isolated integration-test database is still
  required.
- The user reports no RateCard is defined/configured; none has been created or
  seeded. The original Masters page does not provide RateCard CRUD, so adding
  such writes requires a confirmed rule for its `UnitType` and effective-date
  behavior.
- The production host, SQL Server identity/authentication method, release
  keystore, and isolated integration-test database remain unprovided. The API
  deployment target/HTTPS URL is not selected, and macOS/Xcode access is
  unavailable for iOS validation.

### API Reachability Diagnostics

- The supplied `192.168.31.19:33873` is the Android phone's own Wi-Fi address,
  not the development computer. The computer's Wi-Fi address is
  `192.168.31.83`; port `33873` refused the connection.
- The local API's configured development endpoint is loopback-only at
  `http://127.0.0.1:5045`. It was not listening when first checked.
- With the user's approval, started the Development API on loopback port 5045.
  `/health/live` and `/health/ready` both returned HTTP 200 (`Healthy`); the
  readiness check confirms the configured SQL connection answered its
  non-mutating health query. No migration or business-data write was run.
- A physical Android device was initially visible to ADB, but disconnected
  before port forwarding could be configured. No ADB reverse mapping was
  created, and no handset request could be verified.
- The device package listing showed `com.example.mandai`; the current
  application identifier is `mandai.solapurcorporation.org`. Updating or
  installing the current app on the phone was not verified.
- To connect the physical phone to this local API, reconnect it over USB,
  confirm `adb devices` lists it, then run `adb reverse tcp:5045 tcp:5045`.
  The phone build must use
  `--dart-define=API_BASE_URL=http://127.0.0.1:5045`. The API process must
  remain running; a LAN URL is unnecessary for this USB-forwarded setup.

### Payment Error Diagnosis

- The expected local User Secrets key names `Razorpay:KeyId` and
  `Razorpay:KeySecret` are present; their values were not displayed or copied.
- The payment-order request passed the API's credential-presence check, then
  failed while querying `dbo.MobileApiIdempotencyRequests`, which is absent
  from the connected database. The failure occurs before the outbound Razorpay
  order request; no provider order or payment was attempted.
- At the time of this diagnosis, the required SQL migrations were unapplied.
  In addition to the missing idempotency table,
  `2026-12-15_mobile_api_support.sql` alters
  `EmployeeMarketAssignment`, creates receipt-support tables, and grants a
  permission. Apply migrations only to an approved isolated development/test
  database after reviewing the schema and existing data.
- No migration, payment retry, or business-data write was performed.

### Approved Database Migrations

- The user explicitly authorized both reviewed migrations on `MandaiSystemDb`.
  The connection target was verified as `LENOVO\SQLEXPRESS02` /
  `MandaiSystemDb` before execution.
- Applied `database/migrations/20261215_mobile_api_support.sql` followed by
  `database/migrations/20261215_receipt_request_idempotency.sql`. Both
  completed successfully in their transaction-protected scripts.
- Read-only verification confirmed `MobileApiIdempotencyRequests`,
  `ReceiptDownloadTokens`, `ReceiptSmsNotifications`, and
  `PendingReceiptPayments` exist, along with `Receipt.SmsResend` and three
  role grants. The `EmployeeMarketAssignment.IsActive`/`IsPrimary` columns
  and `PendingReceiptPayments` table already existed before migration, so
  those were not added or backfilled.
- No payment order was retried and no payment or receipt transaction was
  created. Razorpay credential presence was observed by the API, but the
  provider has not validated the credentials.

### Pheri Parvana Receipt Form

#### Analysis and Findings

- The configured Pheri identity matches an active Employee account, but that
  account has no active market assignments. The API and legacy application
  restrict markets only for the `Market Officer` role; the Flutter form had
  incorrectly filtered every non-admin role to assigned markets.
- The legacy Pheri workflow defaults validity to the financial-year start
  (April 1) and ends it on March 31. Pheri pricing uses a default base of
  ₹4,100 and ₹450 each for CGST and SGST when no type-specific values apply.
- `BusinessTypes` currently has no active rows. The user supplied the four
  Pheri dropdown values; they are stored as the receipt's existing free-text
  business type, without inserting master data.

#### Changes and Modifications

- Active markets are now shown to Employee accounts; only Market Officers are
  filtered by their active market assignments.
- Selecting Pheri auto-fills the license start/end for the current Indian
  financial year and keeps those dates read-only. Other receipt types do not
  show these fields.
- Pheri's amount defaults to its configured base amount, or ₹4,100 when none
  is configured. Employee accounts cannot edit it; Admin/SuperAdmin retain
  override capability. The calculated base, CGST, SGST and total appear in a
  grouped breakdown card.
- Replaced the free-text Business/Goods field with the user-approved options:
  Vegetables, Fruits, Food grains, and Other goods.
- Added consistent vertical spacing between receipt form fields. Preserved
  the Pheri amount when changing markets.
- No Pheri identity secret, business master data, receipt or payment was
  changed or created.

#### Testing and Verification

- Added widget coverage for an unassigned Employee seeing markets, Pheri
  financial-year dates, the read-only default amount, all four dropdown
  options, the tax/total breakdown, field separation, and preserving the price
  when changing markets.
- `flutter test test\features\receipts\receipt_create_screen_test.dart test\features\receipts\receipt_amount_section_test.dart`
  — passed.
- `flutter test` — all 29 tests passed. Existing PDF test warnings remain:
  built-in Helvetica fonts do not support Unicode.
- `flutter analyze` — passed with no issues.
- `flutter build apk --debug --dart-define=API_BASE_URL=http://127.0.0.1:5045`
  — passed. The updated debug APK is at
  `build/app/outputs/flutter-apk/app-debug.apk`; it was not installed because
  the Android phone was disconnected from ADB.

### Razorpay Checkout Handoff Diagnostics

- Read-only SQL showed two payment-order records created today, both with
  status `Pending`; the latest was created at approximately 15:28 IST. No
  receipt/payment verification was recorded for these orders. Do not retry
  payment until the pending order status is confirmed.
- This confirms the API created orders; it does not confirm the mobile
  checkout activity launched. The built Android merged manifest contains
  `com.razorpay.CheckoutActivity` and resolves Razorpay Checkout SDK 1.6.41.
- The phone initially did not appear in `adb devices`, so checkout logs were
  unavailable. It later connected; filtered Android/Razorpay error logs were
  empty, so the native launch failure remains unconfirmed.
- Updated the payment screen to catch/log asynchronous Razorpay plugin launch
  errors, clear the stuck busy state, and tell the user that an order remains
  pending and must be checked before retrying.
- Added a widget test that simulates a plugin launch error and verifies the
  busy state clears with the pending-order warning.
- `flutter test` — all 30 tests passed.
- `flutter analyze` — passed with no issues.
- Rebuilt `build/app/outputs/flutter-apk/app-debug.apk` with the local API
  base URL and installed it on the connected handset. The local API USB
  reverse mapping was restored, the host liveness endpoint returned HTTP 200,
  and Mandai launched with no startup error in the filtered logs. The Razorpay
  payment flow was not opened again because two orders remain pending.

### Razorpay Checkout Error Follow-up

- The user reported the app warning, “Razorpay checkout could not open. The
  order is pending; verify its status before trying again.” This is generated
  by the Flutter error handler around `Razorpay.open()`; the native/plugin
  exception is separately written to Flutter logs.
- Read-only SQL of `dbo.PendingReceiptPayments` for the last seven days found
  six rows, all `Pending`. The newest was created at
  `2026-12-16 11:28:42 UTC` (16:58:42 IST); `CompletedAt` and `ReceiptId` are
  null. Mandai has no finalized receipt for these orders. This database state
  does not independently confirm Razorpay-side payment state.
- No retry or order creation was performed. At follow-up, `adb devices` had no
  attached handset, so the launch exception could not be collected from
  logcat. Reconcile the order in Razorpay before any retry; reconnect the
  handset to capture the native launch error if further diagnosis is needed.

### Android Local API Reachability Follow-up

- The API liveness endpoint on the development computer returned HTTP 200 on
  port 5045 and was listening on loopback. The installed Android build uses
  `API_BASE_URL=http://127.0.0.1:5045`.
- The phone was connected to ADB, but `adb reverse --list` had no port
  mapping. Android's `127.0.0.1` therefore did not reach the computer's API.
  Restored `adb reverse tcp:5045 tcp:5045`; ADB now reports the mapping.
- `android/app/src/main/AndroidManifest.xml` includes the INTERNET permission.
  No payment was attempted. A direct handset HTTP probe did not return a
  response, so app-to-API behavior still needs confirmation from a normal
  non-payment app request.
- The USB reverse mapping is temporary and can disappear when ADB disconnects.
  Production/mobile use away from this development computer requires a
  deployed HTTPS API URL and a release build configured with that URL.

### Official SMC Logo Rollout

- Kept the root `SMC.png` as the untouched master logo. Generated an optimized,
  transparent, high-resolution Flutter logo asset from its visible alpha
  bounds and a safely inset adaptive-icon foreground from the same source.
- Updated the Flutter splash/login logo asset, Android native splash and
  Android/iOS launcher icons. Replaced the remaining Flutter placeholder or
  stale logo files across iOS launch images, web favicon/PWA icons, macOS app
  icons, and the Windows ICO.
- `dart run flutter_launcher_icons` completed successfully.
- `flutter test` — all 30 tests passed; the existing PDF Helvetica Unicode
  warnings remain. `flutter analyze` — no issues.
- `flutter build apk --debug --dart-define=API_BASE_URL=http://127.0.0.1:5045`
  and `flutter build web --release` both passed. The refreshed APK installed
  and launched on the attached Android phone. iOS/macOS native builds were not
  run in this Windows environment.
- Permanent server reachability remains dependent on deployment: the current
  phone build points to the development computer's loopback API via temporary
  ADB reverse. `mandai.solapurcorporation.org` was later selected, but the API
  is not yet verified at that host.

### Dashboard Signed-In User Header

- The dashboard now reads the authenticated user's `fullName` and `role` from
  the existing session and displays them in a left-aligned identity header
  above the metrics. The name is constrained to one line with ellipsis for
  narrow screens; no API or database changes were needed.
- Added widget coverage for the signed-in Market Officer name and role,
  header alignment, and a long name at a 320-pixel viewport.
- `flutter test test\features\dashboard\dashboard_metric_navigation_test.dart`
  and `flutter analyze` passed. The updated debug APK built, installed, and
  launched on the attached Android handset.

### Office IIS API Endpoint Check

- The user selected office IIS and `mandai.solapurcorporation.org` as the
  intended production API host. DNS resolves the hostname, but HTTPS
  `/health/live` timed out and `/health/ready` returned HTTP 404. The API is
  therefore not verified as deployed at the hostname's root.
- The current development API remains bound to loopback port 5045. The
  installed debug build still uses the local development URL; it has not been
  changed to the unverified domain.
- The user reports IIS is ready and waiting for the application changes. API
  publication, its virtual-directory path, HTTPS binding/certificate, and
  server-side SQL/JWT/SMS/Razorpay settings still need to be applied and
  verified. No credentials were requested or exposed.

### Release APK Preparation

- The user confirmed the intended release API host is
  `https://mandai.solapurcorporation.org` and that the IIS deployment is
  awaiting the completed app changes. Current public health checks still show
  that the API is not published at the domain root.
- The release-signing environment variables
  `ANDROID_KEYSTORE_PATH`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`,
  and `ANDROID_KEY_PASSWORD` were all absent in the build environment. Their
  values were not requested or displayed. No release APK was built and no
  signing key was generated or replaced.
- A debug APK with the logo and dashboard changes was built and installed;
  it is not a distributable signed release. A production APK remains pending
  the existing release keystore being securely available to the build process
  and the API deployment being completed.

## 2026-12-17 — Development OTP Troubleshooting

### Findings

- The local API was not running when OTP connectivity was first checked. It
  has now been started with the Development launch profile on port 5045.
- The handset is connected to ADB and `adb reverse tcp:5045 tcp:5045` is
  configured. The app package is installed and in the foreground.
- `/health/live` and `/health/ready` on the local API both returned HTTP 200;
  SQL readiness is healthy.
- Effective non-secret settings are `Auth:EnableDevelopmentOtp=true` and
  `Sms:Mode=LogOnly`. Development OTPs are not sent by SMS in this mode. The
  API returns the code in its response, and the login screen displays it in
  the status message after Request OTP succeeds.
- No OTP was requested or created during diagnosis. There were no recent OTP
  request rows for the known development employee at the time checked.
- No credentials or OTP values were displayed.

### Request Timeout Follow-up

- The user reported the login screen's request-timeout error. At follow-up,
  the Development API remained healthy on port 5045, SQL readiness returned
  healthy, the Android handset was connected, and the ADB reverse mapping was
  present.
- Read-only SQL showed no OTP request rows dated today, so the reported
  attempt had not reached OTP persistence in the API. Android logs contained
  no connection error detail to identify a lower-level socket failure.
- The debug APK allows cleartext traffic for the local development API, while
  release builds remain HTTPS-only. No API credentials, OTP values, or
  payment operations were exposed or used. A fresh request from the Mandai
  login screen is required to confirm the restored route end-to-end.

### How to Test on the Connected Device

- Keep the Development API process running and the phone connected by USB so
  ADB reverse remains active.
- In Mandai, enter the registered mobile number and tap **Request OTP**. Read
  the development code from the message shown on the login screen; do not
  expect a text message. The code expires after five minutes, with a 60-second
  resend cooldown and a limit of three requests per 15 minutes.
- If the app shows a connection error, verify the API process and ADB reverse
  mapping. Physical Android debug builds use `127.0.0.1` with that reverse
  mapping; emulator builds need `--dart-define=API_BASE_URL=http://10.0.2.2:5045`.
  If it shows a server-side error, use that exact message to diagnose the
  request; do not expose OTPs or gateway credentials in logs or chat.

### Production Deployment Guide

- Created the standalone IIS, SQL Server, API-secret, Android Play Store,
  iOS/TestFlight, device-validation, and release-troubleshooting guide at
  `docs/PRODUCTION_DEPLOYMENT_GUIDE.md`, based on the current .NET 10 API,
  Flutter/Dart constraints, Android package ID, and release-signing guard.
- The guide records that the selected root-domain API health checks and
  release signing are still prerequisites; it does not claim that the IIS
  deployment or store publication has been performed.

## 2026-12-17 — Development OTP Physical Android Routing

- Root cause: Android debug builds defaulted to the emulator-only host
  `10.0.2.2`, even when run on a USB-connected physical phone. `adb reverse`
  forwards the phone's loopback address, so that mismatch caused connection
  timeouts before the OTP request reached the API.
- Android debug builds now default to `127.0.0.1:5045`; use
  `adb reverse tcp:5045 tcp:5045` while the phone is connected. The emulator
  remains supported with
  `--dart-define=API_BASE_URL=http://10.0.2.2:5045`.
- The Development API is healthy at `/health/ready` and keeps development OTP
  responses restricted to loopback callers. With `Auth:EnableDevelopmentOtp`
  enabled, the generated code is shown in the app after a successful request;
  `Sms:Mode=LogOnly` does not send an SMS. Production still requires the live
  SMS provider and HTTPS.
- Before fixing the route, no OTP requests had reached the database in the
  preceding two hours. The Android phone is now connected, the ADB reverse rule
  is active, and a phone-side TCP check to the forwarded API port succeeded.
- The app still needs a fresh **Request OTP** tap to create and display a
  development code. No OTP value or provider credential was read or exposed;
  `Sms:Mode=LogOnly` means no SMS is sent.

## 2026-12-17 — Razorpay Test Credential Binding

- Confirmed `Razorpay:KeyId` and `Razorpay:KeySecret` are present in local .NET
  user-secrets and the key ID is a Test Mode key. Values were not displayed.
- The API already binds these settings in `PaymentsController`: the secret is
  used only server-side for provider order creation and payment verification;
  Flutter receives the key ID with the order response.
- A read-only Razorpay query confirmed the newest order is `created`, with zero
  attempts and zero paid. No test payment was attempted. Native checkout launch
  on the Android device still needs its SDK error diagnosed in Logcat.

## 2026-12-17 — Market Officer OTA/Gale Amount Entry

### Findings and Changes

- Read-only database inspection confirmed the affected Market Officer has an
  active assignment to DAV College. OTA and Gale have no fixed base amount and
  no currently effective RateCard; the configured Parvana fee is ₹10.
- The amount was read-only because the form and API previously reserved manual
  OTA/Gale pricing for Admin/SuperAdmin. No rate was invented or written.
- Per the user's approval, Market Officers may now manually enter OTA/Gale
  amounts for their assigned markets. Quote, cash-receipt, and Razorpay-order
  endpoints validate the user's active database role and still calculate taxes
  and fees on the server.
- Pheri Parvana's fixed amount and designated-user access policy are unchanged.
  No database schema or production data was modified.

### Verification

- `flutter test test\features\receipts\receipt_create_screen_test.dart test\features\receipts\receipt_amount_section_test.dart` — passed; 15 tests, including the new Market Officer entry case and the existing Employee read-only case.
- `flutter analyze` — passed with no issues.
- `dotnet test api\Mandai.Api.Tests\Mandai.Api.Tests.csproj --artifacts-path <isolated temp path>` — passed; 58 tests. The default test output was locked by the already-running Development API, so the successful run used isolated build artifacts without stopping that process.
- `git diff --check` — passed.

## 2026-12-22 — PTN Customer Lookup Fix

### Findings and Changes

- Read-only checks against `localhost\SQLEXPRESS02` / `MandaiSystemDb` found
  113 active Gale and 103 active Ota customer-master rows; supplied sample
  PTNs were present in the database.
- Ota PTNs can be displayed by Excel as numeric strings ending in `.0`, while
  the database stores the same identifiers as integer text. The API previously
  compared the values literally. PTN lookup now removes only a trailing `.0`
  from all-digit identifiers before the exact database match.
- The receipt form now searches as soon as a PTN is entered, even before a
  market is selected. Selecting a market triggers a second, market-scoped lookup
  to enrich the property mapping. When no market is supplied, the API keeps
  Market Officer results within their active assignments.
- The OTA/Gale receipt-entry breakdown hides separate CGST and SGST rows while
  retaining the server-calculated tax amounts and total. Pheri tax details and
  receipt/PDF tax records are unchanged.
- Corrected the local Development SQL Server connection string and the
  malformed localhost CORS origin. Restarted the API; `/health/ready` returned
  `Healthy`, and Android USB port forwarding was confirmed.
- No database rows were changed. No OTP, SMS, payment, or receipt operation
  was performed.

### Verification

- Receipt screen tests: 15 passed, including PTN lookup before market
  selection and market-specific refresh.
- API tests: 63 passed, including Excel `.0` normalization cases.
- `flutter analyze` — passed with no issues.
- Authenticated end-to-end customer lookup on the handset was not performed;
  app login was intentionally not triggered.
