# Pheri Parvana Authorization

**Reviewed:** 2026-12-15

## Source rule

The read-only reference `Security.cs` authorizes Pheri Parvana by finding the
active user whose mobile and trimmed full name match the designated account.
The source identifies that account as **Khajappa Kattimani**. The account's
mobile value is not repeated in this document or embedded in Flutter. Pheri is
not granted to every Market Officer, nor does the SuperAdmin role alone bypass
the source identity rule.

## Mobile/API enforcement

- The API keeps the Pheri identity in protected configuration
  (`Access:PheriMobileNumber` and `Access:PheriFullName`); deployment values
  belong in .NET user-secrets or the deployment secret store.
- The API returns Pheri receipt types only after the active authenticated
  identity passes the server check. Flutter displays only server-returned
  types; it contains no authorized person's name or mobile number.
- Quote, cash creation, Razorpay order, payment verification, receipt reads,
  reports and receipt scopes independently enforce authorization/visibility.
  Direct navigation to `/receipts/new` does not grant Pheri access; an
  unauthorized type selection or API request is rejected by the server.
- Market assignment and receipt permissions remain separate checks.

## Workflow and pricing

The shared mobile receipt form provides applicant name/mobile, address,
business type, validity start date, particulars, payment selection, quote and
receipt details. The API creates the Pheri permit and its receipt detail within
the existing receipt transaction. Validity ends on the financial-year end
derived from the source workflow.

The original default pricing is preserved on the server:

- If no fixed base is configured, the source suggests INR 4,100 and uses INR
  450 each for CGST and SGST.
- If a fixed base is configured, the configured CGST and SGST amounts are
  required. A non-admin account cannot alter the fixed base. An authorized
  Admin override, if the identity is also permitted, records the source's
  `"Admin override"` reason.
- Pheri has no OTA/Gale Parvana fee.

The form clears OTA/Gale identification fields when switching to Pheri. Pheri
uses its own amount breakdown and does not display the OTA/Gale fee.

## Boundaries

The source checkout was not modified. The Pheri identity is configured, not
hardcoded in the mobile client. The API access logic and unit pricing rules
were reviewed, but direct unauthorized-route/API integration tests against an
authenticated database-backed test environment were not run. The reference
does not establish a separate renewal operation; renewal behavior therefore
remains unclaimed and requires a business decision before adding one.
