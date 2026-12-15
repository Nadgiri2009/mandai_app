# Workflow Test Report

## Automated checks run for this change

| Check | Result | Notes |
|---|---|---|
| `dotnet test api\Mandai.slnx --no-restore` | Passed: 15/15 | First attempt could not copy the API apphost because the running API held the file. The API process started for local use was stopped and the same test command then passed. |
| API compilation during `dotnet test` | Passed | The solution and test project built as part of the successful test run. |

## Previously recorded smoke checks

The earlier local demo session successfully used the Development-only OTP and
loaded the dashboard, markets, receipt list, reports, audit logs, profile and
Marathi selector from the local API/database. Empty receipt submission was
rejected by required-field validation. No receipt or payment was saved.

That smoke test found and fixed a receipt-list SQL syntax error. It was not a
complete role matrix or financial workflow test.

## Not run / blocked

- Razorpay test order, success/failure, duplicate callback, timeout, webhook or
  reconciliation tests: no Razorpay test transaction was submitted.
- Cash receipt, customer/property mutation, void, deletion, or master writes:
  no approved disposable database was available for write testing.
- ACL SMS success/failure/resend: provider HTTPS timed out from this host.
- PDF generation/download and thermal printing: not verified end to end.
- Web Forms build/IIS deployment tests: no changes were made to the read-only
  legacy checkout, and this task was scoped to the open workspace.
- Live schema validation or migration execution: no SQL Server connection was
  registered in this session; the migration remains unapplied.
- iOS build: unavailable on this Windows host without macOS/Xcode.
- `flutter analyze` and `flutter test` were not rerun for this API-only change;
  prior workspace documentation records successful runs.

No successful payment, SMS delivery, PDF generation, or production-ready
workflow is claimed by this report.
