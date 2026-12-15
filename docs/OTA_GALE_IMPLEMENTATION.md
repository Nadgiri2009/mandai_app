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
- The base amount field accepts positive INR values with at most two decimal
  places. Changes are debounced and re-quoted by the server; tax fields remain
  read-only. A refresh action fetches the latest configured calculation.
- Switching receipt type or market clears stale amount/property state. The
  property number is included only for OTA/Gale and is required by both the
  cash-create and Razorpay-order endpoints.
- New OTA/Gale receipts no longer receive a synthetic `MOB-AUTO-*` property
  key. Existing historical synthetic keys are not deleted or rewritten.
- The final review, cash-create and Razorpay-order requests all carry the
  requested base amount; the API independently validates it and recalculates
  taxes/fee. The client never calculates taxes.
- Server pricing retains fixed-base and effective `RateCard` selection when
  the user has not supplied an amount. The existing receipt schema is
  unchanged.

## Test evidence and dependencies

The widget test selects OTA then Gale and verifies the visible amount label and
tax values. API pricing tests cover rounding, the configured fee, positive
amount precision, and Pheri-specific source defaults. They do not execute SQL
or validate live configured market rates. See
[the test report](MOBILE_TEST_REPORT.md).

Production behavior still depends on valid `ReceiptTypes`/`RateCard` data and
an active OTA/Gale Parvana fee configuration. No database migration or
financial receipt was executed for this change.
