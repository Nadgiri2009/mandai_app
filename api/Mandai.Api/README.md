# Mandai mobile API

ASP.NET Core 10 Web API for the existing Mandai SQL Server schema. It uses
parameterized ADO.NET (`Microsoft.Data.SqlClient`); there is no EF Core and this
project does not create or alter database objects. Receipt records and
settlement fields are stored in `dbo.New_Receipts`; receipt payment records use
the source application's singular `dbo.Payment` table. Apply the additive
`database/migrations/20261229_mobile_refresh_tokens.sql` and
`database/migrations/20261215_receipt_request_idempotency.sql` migrations before
using OTP session refresh, receipt creation, or payment orders. The legacy
`20261215_mobile_api_support.sql` migration is not required by the source-aligned
API and must not be applied as a substitute for the source schema.
The source schema must also include `dbo.ReceiptFieldConfiguration`; the API
serves the current web configuration to mobile clients and validates configured
required fields before receipt creation. Apply
`webforms/database/receipt_owner_permanent_location_snapshot.sql` to existing
databases before using receipt creation or payment verification; it adds the
nullable receipt snapshot column used by the mobile API.

## Run and configure

Set deployment-specific values through environment variables, user secrets, or
an external secret store. Never commit credentials.

```powershell
$env:Jwt__SigningKey = '<random secret, at least 32 bytes>'
$env:ConnectionStrings__MandaiDb = 'Server=<server>;Database=<database>;...'
dotnet run --project api\Mandai.Api
```

Required JWT setting: `Jwt:SigningKey`. The API refuses to start if it is absent
or shorter than 32 bytes. Optional `Jwt:Issuer`, `Jwt:Audience` and
`Jwt:AccessTokenMinutes` have safe non-secret defaults.

OTP delivery requires all of `Sms:AppId`, `Sms:UserId`, `Sms:Password`,
`Sms:Sender`, and `Sms:DltTemplateId`; `Sms:Endpoint` defaults to the current
ACL gateway endpoint. If delivery is not configured, `request-otp` returns
503 unless the local Development OTP mode below is enabled. OTP requests expire
in five minutes, have a three-attempt limit, a 60-second cooldown, and the same
mobile/IP request windows as the source application.

For local development only, enable `Auth:EnableDevelopmentOtp`. It generates
codes for any active registered mobile account and returns the code in the
response, but only to loopback callers. It does not call ACL and must never be
enabled in production. When disabled, the existing ACL SMS behavior is
unchanged.

```powershell
dotnet user-secrets set "Auth:EnableDevelopmentOtp" "true" --project api\Mandai.Api
```

For a USB-connected Android phone, start the API with the `http` launch profile,
then run `.\scripts\prepare-android-dev.ps1` from the repository root before
launching the app in Android Studio. Debug Android builds use the forwarded
loopback address by default. USB disconnects and device reboots clear ADB
reverse mappings, so run the script again after reconnecting. Android
emulators can use the forwarded loopback address or
`--dart-define=API_BASE_URL=http://10.0.2.2:5045`. Release builds require
`--dart-define=API_BASE_URL=https://<deployed-api-host>`; a production API URL
must be configured before distributing the app.

For local testing, generate a **Test Mode** key pair in the Razorpay Dashboard,
then store it only in the API project's .NET user-secrets store:

```powershell
dotnet user-secrets set "Razorpay:KeyId" "rzp_test_<key_id>" --project api\Mandai.Api
dotnet user-secrets set "Razorpay:KeySecret" "<test_key_secret>" --project api\Mandai.Api
dotnet run --project api\Mandai.Api --launch-profile http
```

Replace the placeholders locally; never send the key secret in chat or commit
it. The API reads `Razorpay:KeyId` and `Razorpay:KeySecret`; it returns only
the key ID to Flutter when creating an order. The secret is used server-side
for order creation and signature/payment verification. Without both settings,
payment endpoints return 503. Configure
`Access:PheriMobileNumber` and `Access:PheriFullName` with the designated active
account's identity to enable Pheri Parvana. Both settings default empty, which
denies that access; no personal identity is embedded in the API or Flutter app.

Swagger/OpenAPI JSON is served at `/openapi/v1.json`. No live database,
credentials, or provider are needed to build and run the focused unit tests.

## Mobile JSON conventions

JSON uses camelCase. Responses are direct DTOs, not `{ data: ... }` envelopes.
Paged lists are:

```json
{ "items": [], "totalCount": 0, "page": 1, "pageSize": 25 }
```

`GET /api/v1/users/me` and `POST /api/v1/auth/verify-otp`'s `user` property use:

```json
{
  "userId": 12,
  "employeeSerialNo": 12,
  "fullName": "Database value",
  "mobileNumber": "Database value",
  "role": "Employee",
  "permissions": [],
  "assignedMarkets": [
    { "marketId": 1, "marketName": "Database value", "isPrimary": true }
  ]
}
```

Collections are always present; `permissions` and `assignedMarkets` are empty
arrays when there are no rows. OTP verify returns
`{ "accessToken": "...", "refreshToken": "...", "user": { ... } }`.
`POST /api/v1/auth/refresh` returns the same shape. Refresh tokens are
single-use/rotated and only SHA-256 token hashes are persisted.

The receipt draft shared by quote, cash creation, and payment order is:

```json
{
  "marketId": 1,
  "receiptTypeId": 1,
  "ptnNumber": "PTN-123",
  "customerName": "Name",
  "customerMobile": "0000000000",
  "propertyNumber": "A-123",
  "pethId": 4,
  "zoneId": 2,
  "amountReceived": 100.00,
  "applicantAddress": null,
  "businessType": null,
  "licenseValidFrom": null,
  "particulars": null
}
```

Do not send tax, fee, total, status, payment mode, financial year, or receipt
number. Those values are selected/calculated server-side from active existing
master rows. `pethId` is required and must be active; `zoneId` is optional and,
when supplied, must be active. PTN lookup is a read-only endpoint backed by
the source customer/property masters. Receipt creation revalidates the PTN and
market mapping, stores the PTN on `dbo.New_Receipts`, and resolves balances
from a unique property mapping or the validated PTN; client-supplied customer
or property IDs are not trusted. Omit `amountReceived` for full payment, or
send a positive amount no greater than total payable, rounded to two decimal
places, for partial payment. Pheri drafts require
applicant address, business type, receipt
particulars, validity date, an active `FixedAccountHeadId`, and the designated
identity. Pheri particulars and detail amount are stored on
`dbo.New_Receipts`.
`POST /api/v1/receipts/quote` returns
`{marketId,receiptTypeId,financialYear,baseAmount,cgstAmount,sgstAmount,parvanaFeeAmount,totalAmount,previousAmount,previousAmountPaid,previousOutstandingBalance,currentAmount,totalPayableAmount}`.
`totalAmount` and `currentAmount` are the current receipt amount; the amount
charged includes any previous outstanding balance. The quote is a preview;
creation recalculates inside its transaction and persists previous amount,
previous amount paid, current amount, total payable, amount received, and
remaining balance with the receipt.

## Routes

All routes below are prefixed `/api/v1`. Except for auth request/verify/refresh,
all require `Authorization: Bearer <accessToken>`.

| Method and route | Purpose and response |
|---|---|
| `POST /auth/request-otp` | Body `{mobileNumber}`; generic 202 if active account may receive OTP. 429 on source rate limits; 503/502 on unavailable/failed SMS. |
| `POST /auth/verify-otp` | Body `{mobileNumber,otp}`; token response above. OTP expires after five minutes, and is one-use with max three attempts. |
| `POST /auth/refresh` | Body `{refreshToken}`; rotates the refresh token and returns token response. |
| `POST /auth/logout` | Authenticated body `{refreshToken}`; revokes the user's matching refresh token; 204. |
| `GET /users/me` | Current-user DTO above. |
| `GET /permissions` | Array of active database role permissions `{code,name}`. |
| `GET /dashboard` | SQL-backed `{todayTotal,monthTotal,cashTotal,onlineTotal,paidReceiptCount,pendingReceiptCount}`. |
| `GET /markets` | Active markets; Market Officer sees only current assignments. |
| `GET /receipt-types` | Active Ota/Gale; includes Pheri types only for configured authorized identity. |
| `GET /receipt-field-configuration` | Current source-defined field labels, types, visibility, requiredness, display order, type conditions, and configuration version; receipt-create permission required. |
| `GET /peths` | Active Peth choices, with Marathi and English names. |
| `GET /zones` | Active optional Zone choices, with Marathi and English names. |
| `GET /customers/lookup?ptnNumber=&marketId=` | PTN lookup; `marketId` is optional. Without it, returns customer details immediately; Market Officer results are restricted to active assignments. Supplying it adds that market's property mapping. Accepts Excel's numeric `.0` suffix; 404 if no active mapping exists. |
| `GET /customers?search=&page=1&pageSize=25` | Paged matching customers with a visible receipt; search matches name/mobile/email. |
| `POST /receipts/quote` | Receipt draft above; server-calculated preview DTO. |
| `GET /receipts?search=&status=&from=YYYY-MM-DD&to=YYYY-MM-DD&page=1&pageSize=25` | Paged receipt summary, restricted to visible receipt types and role scope. |
| `POST /receipts` | Cash receipt draft; calculates amounts and transactionally writes customer/property/receipt/payment/audit (and Pheri permit fields when allowed). Returns created receipt DTO. |
| `GET /receipts/{id}` | Receipt details, including Peth/Zone and settlement summary; hidden/not-found for out-of-scope or unauthorized Pheri receipts. |
| `GET /receipts/{id}/pdf` | Proxies the source Web Forms PDF service using a short-lived token stored on `dbo.New_Receipts`; requires `LegacyReceipts:PublicBaseUrl` (environment variable `LegacyReceipts__PublicBaseUrl`) to be configured as the HTTPS base URL of the Web Forms app. |
| `GET /receipt-download?token=` | Anonymous PDF download using the stored, expiring token. |
| `POST /receipts/{id}/sms/resend` | Resends the source receipt PDF link; requires the receipt SMS permission, live ACL configuration, and an HTTPS public URL. |
| `POST /receipts/{id}/void` | SuperAdmin only, body `{reason}`; sets source `Void` status and audit entry. |
| `DELETE /receipts/{id}` | SuperAdmin only; source-compatible soft-delete and audit entry. |
| `POST /payments/orders` | Same receipt draft (no wrapper); creates a Razorpay order for the selected amount received, defaulting to total payable, and persists the payable snapshot with the pending draft. Returns `{orderId,amountInPaise,currency,keyId}`. |
| `POST /payments/verify` | Body `{orderId,paymentId,signature}`; validates signature and captured amount against the persisted order total, then finalizes the receipt. Repeating a completed order returns its existing receipt. |
| `POST /payments/recover-captured` | Authenticated receipt creator; checks that account's pending orders directly with Razorpay and finalizes only when exactly one captured payment matches its order, amount, and INR currency. It never creates a new payment. |
| `GET /reports?from=YYYY-MM-DD&to=YYYY-MM-DD&groupBy=day\|market\|employee` | SQL-backed collection summary array; max 367 days. |
| `GET /audit-logs?from=&to=&page=1&pageSize=50` | Paged audit history; Admin/SuperAdmin only. |
| `GET /masters/markets` | All markets; Admin/SuperAdmin. |
| `GET /masters/receipt-types` | Receipt types and fixed amount/tax fields; Admin/SuperAdmin. |
| `GET /masters/gst-configurations` | Existing GST configuration rows; Admin/SuperAdmin. |
| `GET /masters/business-types` | Existing business types; Admin/SuperAdmin. |
| `GET /masters/education-types` | Existing education types; Admin/SuperAdmin. |
| `GET /masters/account-heads` | Active account heads; Admin/SuperAdmin. |
| `GET /masters/roles` | Existing roles; Admin/SuperAdmin. |
| `GET /masters/employees` | Existing users and role fields; Admin/SuperAdmin. |

Validation errors have direct shape `{code,message}`. No response fabricates
receipt, customer, market, or payment data.

## Access rules and known gaps

- Receipt access matches the Web Forms rule: ordinary accounts see Ota/Gale;
  Pheri types are restricted to the active account matching the externally
  configured mobile/name. No identifier is checked into source.
- Market Officers are scoped to active, currently assigned markets. Employees
  are scoped to receipts they issued. Other roles have existing market-wide
  receipt visibility. Receipt numbering is serialized by market and financial
  year using the source `New_Receipts.MarketLastNumber` value.
- Receipt PDF generation remains in the source Web Forms service; the API
  stores and validates expiring download tokens on `dbo.New_Receipts` and
  proxies the PDF response. SMS resend updates the source receipt's notification
  fields and calls ACL only when explicitly configured for live mode. Neither
  live PDF hosting nor live SMS delivery was exercised during local validation.
- Peth/Zone API endpoints are read-only for receipt selection. Master CRUD and
  Excel import/export workflows (including Peth, Zone, Gale, and Ota) are not
  exposed by the mobile API. Market/type/GST/employee/role mutation APIs and
  permission administration are not yet exposed. Report GST totals,
  customer/property history views, credit-note void workflows, and Razorpay
  webhooks are not implemented. Verification is the
  authenticated API request plus Razorpay signature and captured-payment lookup;
  this project does not claim a webhook implementation.
- The source-aligned receipt and payment paths use `dbo.New_Receipts` and
  singular `dbo.Payment`. The idempotency migration creates
  `dbo.MobileApiIdempotencyRequests`; do not apply the older mobile API support
  migration, which targets the former plural receipt/payment schema.
