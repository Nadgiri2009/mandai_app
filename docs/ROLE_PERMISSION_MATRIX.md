# Role and Permission Matrix

Roles below are seeded by `database/schema.sql`. The legacy app mixes
`RolePermissions` checks with hard-coded role checks, so these are observed
behaviors by screen—not a single, consistently enforced authorization policy.

| Database role | Verified behavior in reference code |
| --- | --- |
| `SuperAdmin` | Seeded all current permission codes; may access Masters and Audit Logs; only role allowed to void or soft-delete receipts and delete markets. Can override receipt base amounts. |
| `Admin` | May access Masters and Audit Logs; can override receipt base amounts; receives `Receipt.SmsResend`. Receipt void/soft-delete handlers remain SuperAdmin-only. |
| `Market Officer` | Receipt creation/list/dashboard and report queries are scoped to active market assignments in their respective code paths. Seeded receipt, payment, report-view, and market-view permissions; SMS resend is granted by a separate SQL script and checked by permission plus market assignment. |
| `Employee` | Dashboard and receipt list are restricted to receipts created by that user; logged-in PDF access is also creator-scoped. The receipt form and reports do not consistently apply that same employee scope. |
| `Auditor` | The PDF access query grants broad receipt access. The role has no seeded permission rows in the schema excerpt; other pages do not consistently enforce a permission matrix. |
| `Market Supervisor` | The PDF access query grants broad receipt access. No role-permission grants or market-assignment checks for this role were found in the inspected query paths. |

## Receipt type restriction

Ota and Gale receipt access is allowed for normal active accounts. Receipt /
Pheri/Feri Parvana access is additionally restricted by `Security.cs` to one
active account whose stored identity matches the designated name and mobile;
the role alone does not grant this access. Do not copy that identity into the
mobile client.

## Market and audit restrictions

- Market Officer market filtering uses active assignments; receipt and
  dashboard paths also check assignment end date. The report query checks
  `IsActive` but omits the end-date predicate.
- Audit Logs and audit-detail access require `SuperAdmin` or `Admin`.
- Customer search filters by visible receipt type but does not apply the same
  employee or market scope used by receipt listing.
- Server-side authorization is required for every mobile endpoint. Hiding UI
  actions is not an authorization control.

## New mobile API implementation

The API uses the verified role names, checks restricted Pheri authorization
server-side, scopes Market Officer queries to active assignments, scopes
Employee receipt queries to their own receipts, and restricts audit access to
Admin/SuperAdmin. These rules are implemented in the new API and remain
unverified against a live database. Master reads require Admin/SuperAdmin and
the master-view permission; master mutations are not implemented.
