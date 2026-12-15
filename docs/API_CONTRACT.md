# Mobile API Contract

The API implementation is in `api/Mandai.Api`. It is a new ASP.NET Core API
for the existing SQL Server system, not an endpoint set provided by the
read-only Web Forms application. JSON property names are the camel-case
serialization of the API DTOs. Error responses use `{ "code": "...",
"message": "..." }`.

All business endpoints require a bearer access token unless stated otherwise.
The API must be hosted behind HTTPS. Flutter does not connect directly to SQL
Server or provider APIs.

## Routes implemented

| Method | Path | Purpose |
| --- | --- | --- |
| POST | `/api/v1/auth/request-otp` | Request OTP for a registered mobile number |
| POST | `/api/v1/auth/verify-otp` | Verify OTP and issue access/refresh tokens and user access data |
| POST | `/api/v1/auth/refresh` | Refresh session tokens |
| POST | `/api/v1/auth/logout` | Revoke refresh session |
| GET | `/api/v1/users/me` | Current employee profile |
| GET | `/api/v1/permissions` | Current role permissions |
| GET | `/api/v1/markets` | Active markets visible to the user |
| GET | `/api/v1/receipt-types` | Receipt types visible to the user |
| GET | `/api/v1/dashboard` | Scoped collection totals and market/employee breakdowns |
| GET | `/api/v1/customers` | Scoped, paged customer search (`search`, `page`, `pageSize`) |
| GET | `/api/v1/customers/{id}` | Customer and permitted receipt history |
| POST | `/api/v1/receipts/quote` | Server-side receipt amount quote |
| GET | `/api/v1/receipts` | Scoped, paged receipt search and filters |
| GET | `/api/v1/receipts/{id}` | Authorized receipt details |
| POST | `/api/v1/receipts` | Create cash receipt |
| POST | `/api/v1/receipts/{id}/void` | Authorized receipt void |
| DELETE | `/api/v1/receipts/{id}` | Authorized soft delete |
| GET | `/api/v1/receipts/{id}/pdf` | Authorized PDF retrieval through legacy PDF service |
| GET | `/api/v1/receipt-download?token=...` | Public receipt download by expiring token |
| POST | `/api/v1/receipts/{id}/sms/resend` | Authorized receipt SMS resend |
| POST | `/api/v1/payments/orders` | Create Razorpay order using server-calculated amount |
| POST | `/api/v1/payments/verify` | Verify signature and captured payment server-side |
| GET | `/api/v1/reports` | Authorized, paged collection/GST/parvana reports |
| GET | `/api/v1/audit-logs` | SuperAdmin/Admin audit search |
| GET | `/api/v1/masters/markets` | Admin/SuperAdmin market master read |
| GET | `/api/v1/masters/receipt-types` | Admin/SuperAdmin receipt type read |
| GET | `/api/v1/masters/gst-configurations` | Admin/SuperAdmin GST configuration read |
| GET | `/api/v1/masters/business-types` | Admin/SuperAdmin business type read |
| GET | `/api/v1/masters/education-types` | Admin/SuperAdmin education type read |
| GET | `/api/v1/masters/account-heads` | Admin/SuperAdmin account-head read |
| GET | `/api/v1/masters/roles` | Admin/SuperAdmin role read |
| GET | `/api/v1/masters/employees` | Admin/SuperAdmin employee read |

Receipt list filters include `search`, `marketId`, `receiptTypeId`, `status`,
`paymentMode`, `from`, `to`, `page`, and `pageSize`. Reports use `reportType`,
`from`, `to`, optional `marketId`/`employeeId`, `page`, and `pageSize`. Audit
logs use optional `from`, `to`, `employee`, `module`, and `action`, with paging.
Date filters use `yyyy-MM-dd`; page size is bounded by the API.

## Rules enforced by the API

- Receipt calculations, receipt numbering, cash creation, payment
  verification, and payment status are server-side.
- Receipt/customer/report queries apply role and market/employee scope;
  receipt-type restrictions are checked against the configured server identity
  rather than trusted from client input.
- Receipt PDF access requires an authorized active paid receipt. Public
  download tokens are random, stored as hashes, and expire.
- The mobile receipt preview/print/share actions generate the PDF from the
  authorized receipt detail response and use the server-returned amounts;
  they do not depend on the legacy PDF host. The API PDF route remains a
  legacy-service proxy for direct API clients.
- Audit-log access is restricted to Admin/SuperAdmin. Master reads require
  Admin/SuperAdmin plus the master-view permission.
- SQL values are parameterized. Provider credentials are read from server
  configuration, never from Flutter.

## Required deployment configuration

Supply configuration through the deployment's protected environment/secrets
store; do not commit secrets:

- `ConnectionStrings__MandaiDb` for an approved development/test or production
  database connection.
- `Jwt__SigningKey` (random secret of at least 32 bytes); issuer/audience and
  access-token lifetime may also be configured.
- OTP ACL settings `Sms:Sender`, `Sms:UserId`, `Sms:Password`, `Sms:AppId`,
  `Sms:DltTemplateId`, and optionally `Sms:Endpoint`.
- Resend ACL settings `Sms:Acl:AppId`, `Sms:Acl:UserId`, `Sms:Acl:Password`,
  `Sms:Acl:Sender`, and `Sms:Acl:DltTemplateId`, plus `Sms:Mode=Live`.
- `Razorpay__KeyId` and `Razorpay__KeySecret` for live payments.
- `Receipts__PublicBaseUrl` and `Receipts__DownloadLinkExpiryDays` for
  downloadable receipt links.
- `LegacyReceipts__PublicBaseUrl` for the HTTPS legacy PDF service.
- The server-side Pheri authorization settings, populated only from the
  approved source-system identity configuration.

The sample appsettings connection string points to local development SQL and
is not a production connection. Never use production data for development
validation without explicit authorization.

## Local development configuration

The current local setup uses `localhost\\SQLEXPRESS02` and the existing
`MandaiSystemDb` database. Connection and JWT signing key values are stored in
.NET user-secrets, not in this repository. Development CORS permits only the
Flutter web origins `http://localhost:8081` and `http://127.0.0.1:8081`.

For a local demo without sending an OTP SMS, enable the Development-only,
loopback-only OTP path with:

```powershell
dotnet user-secrets set "Auth:EnableDevelopmentOtp" "true" --project api\\Mandai.Api
dotnet user-secrets set "Auth:DevelopmentOtpMobileNumber" "<registered-demo-mobile>" --project api\\Mandai.Api
```

In the Development environment, requests from localhost receive a generated
six-digit OTP in the response and in the Flutter login message. The normal OTP
hashing, expiry, attempt limits and verification remain in effect. This path
does not call ACL and only works for the one configured demo account. Both
settings are local user-secrets; this mode must never be enabled outside local
development and does not verify SMS delivery.

Run the API from the workspace root:

```powershell
dotnet run --project api\\Mandai.Api --launch-profile http
```

The API listens at `http://localhost:5045`; OpenAPI is available at
`http://localhost:5045/openapi/v1.json`. Run the Flutter web client with:

```powershell
flutter run -d chrome --web-port 8081 --dart-define=API_BASE_URL=http://localhost:5045
```

The selected database connection and required base tables were checked
read-only. `ReceiptDownloadTokens` and `ReceiptSmsNotifications` are absent
from this database, so API PDF-token/SMS-notification operations are not ready
against it. No schema changes were made. Do not apply migrations or use a
production database without explicit approval.

An additive, idempotent migration for older `EmployeeMarketAssignment`
schemas and missing PDF/SMS/payment support tables is authored at
`database/migrations/20261215_mobile_api_support.sql`. It has not been run;
verify the target schema and obtain approval before applying it.

## Not yet implemented or verified

- No Razorpay webhook endpoint/reconciliation worker is implemented.
- Master endpoints are read-only; mutation/transactional fee-history and
  employee/assignment/role-permission workflows are not covered.
- No live SQL Server, ACL, Razorpay, or legacy PDF service has been configured
  or tested in this workspace. The API contract is source code, not proof of
  deployment or production connectivity.
