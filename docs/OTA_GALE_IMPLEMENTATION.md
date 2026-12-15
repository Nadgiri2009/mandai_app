# OTA/Gale Implementation

**Reviewed:** 2026-12-15

## Verified source behavior

The read-only `NewReceipt.aspx.cs` receipt workflow shows the amount section
when a market and receipt type are selected. It prefills `FixedBaseAmount`, or
otherwise the effective market/type rate from `RateCard`. The base amount is
editable. For OTA and Gale:

- CGST is 9% of the entered base amount.
- SGST is 9% of the entered base amount.
- Each tax line is rounded to two decimals using .NET `Math.Round` behavior
  (`MidpointRounding.ToEven`).
- The configured `OtaGaleParvanaConfiguration.ParvanaFeeAmount` is also part
  of the total: `base + CGST + SGST + Parvana fee`.
- The OTA/Gale identification number is required to create a receipt. The
  original saves/reuses the property by market and number.

This configured fee is retained; the displayed total is not merely the sum of
base amount and the two tax lines.

## Mobile correction

- Selecting a market and OTA/Gale type now requests a quote immediately from
  the API and shows the base amount, CGST, SGST, configured fee and total in
  the form without requiring the review action.
- Only an authenticated `Admin` or `SuperAdmin` may edit the OTA/Gale base
  amount. The API checks the active user's current role in SQL Server and
  returns `canEnterBaseAmount`/`requiresManualAmount` with the quote. If no
  fixed amount or active rate exists, an authorized administrator receives an
  empty editable field, the live fee and one informational message. An
  ordinary employee remains read-only and cannot continue without configured
  pricing.
- The amount field accepts positive INR values with at most two decimal
  places. Changes clear the old breakdown and automatically request a fresh
  server quote; tax fields remain read-only. A refresh action fetches the
  latest configured calculation.
- Switching receipt type or market clears stale amount/property state. The
  property number is included only for OTA/Gale and is required by both the
  cash-create and Razorpay-order endpoints.
- New OTA/Gale receipts no longer receive a synthetic `MOB-AUTO-*` property
  key. Existing historical synthetic keys are not deleted or rewritten.
- The final review, cash-create and Razorpay-order requests carry the
  requested base amount; a shared API pricing resolver independently
  validates the role and amount, reads the current global fee at
  `ConfigurationId=1`, and recalculates 9% CGST and 9% SGST with decimal
  arithmetic. The client never calculates taxes or the final total.
- Server pricing prefers `FixedBaseAmount`, otherwise the latest `RateCard`
  matching both market and receipt type with UTC effective-date checks. The
  existing receipt schema is unchanged.

## Test evidence and dependencies

The receipt-screen tests cover the no-rate administrator and employee states,
manual amount recalculation, and layouts at 320, 360, 390, 430, 600, 768 and
1024 logical pixels. API unit tests cover role-gated manual pricing, fixed
amount precedence, RateCard fallback, tax rounding and live-fee inclusion.
The RateCard SQL criteria are verified in code; no database integration test
was run to inspect live market rates or the current fee value. See
[the test report](MOBILE_TEST_REPORT.md).

Production behavior still depends on valid `ReceiptTypes`/`RateCard` data and
an active OTA/Gale Parvana fee configuration. The additive request-idempotency
migration was added but not executed; apply it before deploying the updated
receipt-creation API. No financial receipt was created during this work.
