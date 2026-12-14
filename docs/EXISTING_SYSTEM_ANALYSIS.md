# Existing System Analysis

## Sources inspected (read-only)

- Reference checkout: `C:\Users\16507\Downloads\mandai aspx`
- Git remote: `https://github.com/Nadgiri2009/mandai_1.git`
- Web Forms README/deployment docs, C# page code-behind, receipt/PDF/SMS
  services, and SQL DDL/migration scripts.
- The reference working tree was clean when inspected. No reference files or
  database were changed.

## Existing system

- Classic ASP.NET Web Forms on .NET Framework 4.8, SQL Server, Forms
  Authentication, and parameterized ADO.NET. The README explicitly states
  there are no ASP.NET Core Web API controllers or API service.
- The database schema defines users, roles and permissions, markets and
  employee-market assignments, customers/properties, receipt types/rate cards,
  GST, receipts, payments, pending payment orders, SMS, PDF download tokens,
  audit logs, OTP requests, and receipt sequences.
- The current workspace began as a separate Flutter starter and now contains
  the mobile client foundation plus a newly implemented ASP.NET Core API. The
  API has not been connected to a live/test SQL Server or external providers.
- The user supplied `SMC.png`; the image is used without drawing or altering
  the source asset. A separate official color/type/spacing guide was not
  supplied, so visual branding beyond the provided logo is not claimed to be
  formally approved.

## Mobile/backend dependency

The legacy application executes SQL directly and does not expose a mobile API.
A new server-side API and OpenAPI endpoint discovery have been added to this
workspace. The API remains an un-deployed integration layer requiring approved
database/provider configuration and test-environment verification. Flutter
must not connect directly to SQL Server or call Razorpay/ACL with provider
secrets.

See [ROLE_PERMISSION_MATRIX.md](./ROLE_PERMISSION_MATRIX.md),
[BUSINESS_WORKFLOW.md](./BUSINESS_WORKFLOW.md), and
[API_CONTRACT.md](./API_CONTRACT.md).
