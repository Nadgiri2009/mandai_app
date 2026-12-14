# Business Workflow

The following describes behavior observed in the read-only Web Forms source
and SQL scripts, then distinguishes the new API implementation and remaining
verification needs. It is not a substitute for live test data or production
approval.

## Sign-in

- Users sign in with their registered 10-digit mobile number and a six-digit
  OTP. OTP values are hashed at rest, expire after five minutes, and allow at
  most three verification attempts.
- Request limits are one per mobile per 60 seconds, three per mobile per
  15 minutes, and ten per source IP per hour.
- OTP delivery is ACL SMS in `Live` mode; otherwise the application reports
  the generic "may be sent" message and does not display the OTP. Forms
  Authentication issues an eight-hour cookie.
- Although a refresh-token table exists in the schema, no mobile token/refresh
  API was found.

## Receipts and amounts

- Receipt types seeded by the schema include Ota, Gale, and Receipt (the
  restricted Receipt type is labelled Pheri Parvana in the form).
- Ota/Gale amounts use 9% CGST and 9% SGST and the configured OTA/Gale
  Parvana fee (schema initialization: INR 10.00).
- Other configured receipt types use the most specific effective market GST
  configuration, falling back to global configuration; the rate card supplies
  a suggested amount.
- Receipt/Pheri Parvana pricing uses fixed type values when configured and
  fixed CGST/SGST defaults otherwise. Admin/SuperAdmin can override the
  amount where fixed pricing exists; the override reason is stored.
- A financial year starts April 1. Receipt sequences are incremented under SQL
  locks per market and financial year and formatted as `YYYY-YY-NNNN`.
- Receipt creation stores customer/property details and amount breakdown in a
  transaction. Online payment data is persisted as a pending order before a
  receipt number/receipt is created.

## Payments, PDF, and SMS

- Cash receipts are recorded as paid in the receipt transaction.
- Razorpay orders are created server-side. The backend verifies the HMAC
  signature; pending-order ownership and status are checked; a completed order
  is idempotent and does not create a duplicate receipt. A second legacy
  payment-finalization path exists. No webhook reconciliation handler was
  found.
- PDF downloads require a paid, active receipt. Authenticated downloads check
  role/ownership and receipt type; customer links use a random expiring token
  stored hashed. The legacy PDF is rasterized for a 58 mm paper width.
- Paid receipt SMS includes the PDF link and is sent through ACL only in `Live`
  mode. Initial notifications are unique per receipt; resend checks permission
  and market access. Delivery failures are recorded.

## Search, reporting, audit, and masters

- Receipt search supports date, employee, query, payment mode, status, sorting,
  and paging. SuperAdmin may soft-delete; SuperAdmin may void from details.
- Customer search includes permitted customer/property/receipt history.
- Dashboard shows today/month paid collection, cash/online totals, receipt and
  pending counts, plus market/employee summaries; scopes vary by role.
- Reports provide date, employee, or market collection summaries and a GST
  breakdown. The inspected page does not implement separate cash/online or
  Pheri-specific reports or report export.
- Audit history is append-only at the database layer and is limited to
  SuperAdmin/Admin. Filters include employee, module, action, dates, and
  success; authorized users can inspect record details.
- Masters include markets, receipt types, GST, OTA/Gale fee and fee history,
  employees, and role selection. Configuration changes are audited; the
  OTA/Gale fee update and history insert are transactional. Market assignments
  and role-permission editing were not present in the inspected Masters UI.

The workspace now contains mobile API endpoints for the listed client flows,
but live DB/provider behavior remains unverified. The new API applies explicit
role/market/employee scoping; confirm any intentional difference from legacy
page-specific rules with the system owner before production deployment.
