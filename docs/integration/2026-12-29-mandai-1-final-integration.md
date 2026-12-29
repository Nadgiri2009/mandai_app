# Mandai 1 to mandai_app Final Integration Report

## Git details

- Source repository: `Nadgiri2009/mandai_1`
- Source branch: `main`
- Latest source commit: `f774177634b94f5afc2ddbfd135b920f286747d8`
- Destination repository: `Nadgiri2009/mandai_app`
- Destination branch at integration start: `main`
- Destination start commit: `135f8f3ed422054f6773d742a84e8f34002c6c63`
- Recovery branch: `backup/main-before-mandai-1-sync-2026-12-29`
- Integration branch: `integration/mandai-1-to-mandai-app-2026-12-29`
- Integration commit: `a7bda30edfa12e0e6ce6b5cbe022aaba7c2ec0b5`
- Integration branch pushed: yes
- Pull request: not created because GitHub CLI authentication was unavailable; manual PR URL:
  `https://github.com/Nadgiri2009/mandai_app/pull/new/integration/mandai-1-to-mandai-app-2026-12-29`

The current destination `main` was not modified. The recovery branch was pushed before integration. The dedicated integration branch was pushed to `origin`.

## Source-to-destination comparison

The complete pre-integration comparison is recorded in:

- `docs/integration/2026-12-29-mandai-1-complete-comparison.md`

Comparison summary:

- Source files inspected: 115
- Identical: 60
- Different / controlled merge required: 29
- New/missing in destination: 25
- Excluded environment/build output: 1
- Destination-only Web Forms files: 0

The latest source commit changed `NewReceipt.aspx`, `NewReceipt.aspx.cs`, and `Styles/site.css`. Its parent commit changed `DOCX/DEPLOYMENT.md`, `NewReceipt.aspx`, `NewReceipt.aspx.cs`, and `database/centralized_receipt_admin.sql`. The source latest worktree was used as the source of truth for code and assets.

## Integration changes

Integration commit `a7bda30` contains:

- 46 files changed
- 21 modified files
- 25 added files
- 0 deleted files
- 2,367 insertions
- 521 deletions

Modified Web Forms files:

- `webforms/AuditLogs.aspx`
- `webforms/AuditLogs.aspx.cs`
- `webforms/AuditLogs.aspx.designer.cs`
- `webforms/DATABASE_MIGRATION.sql`
- `webforms/ExcelMasterService.cs`
- `webforms/MandaiWebForms.csproj`
- `webforms/MasterData.aspx`
- `webforms/MasterData.aspx.cs`
- `webforms/MasterData.aspx.designer.cs`
- `webforms/Masters.aspx.cs`
- `webforms/NewReceipt.aspx`
- `webforms/NewReceipt.aspx.cs`
- `webforms/ReceiptDetail.aspx.cs`
- `webforms/ReceiptPdfGenerator.cs`
- `webforms/ReceiptVerificationService.cs`
- `webforms/Site.master`
- `webforms/Styles/site.css`
- `webforms/Web.config`
- `webforms/database/centralized_receipt_admin.sql`
- `webforms/database/hawker_receipt_qr_verification.sql`
- `webforms/database/schema.sql`

Added files:

- Six Postman instruction files under `.github/instructions/`
- Complete comparison report
- `webforms/App_Data/SourceWorkbooks/Market-2-04-11-2025.xlsx`
- `webforms/App_Data/SourceWorkbooks/Peth.xlsx`
- `webforms/database/hawker_fixed_pricing.sql`
- 16 source DOCX/PDF/image/presentation/HTML assets under `webforms/docs/`

The source `ReceiptPdf.aspx.cs` and `ReceiptDetail.aspx.cs` files were synchronized to the latest source implementation, with the destination-specific payment-reference fallback retained. `ReceiptVerificationService.cs` additionally retains both transaction-payment and gateway-payment fallback to `TransactionReference=ReceiptNumber`.

## Excel workbook synchronization

All seven workbooks were copied from the source worktree without conversion or recreation:

- `Market-2-04-11-2025.xlsx` -> `webforms/App_Data/SourceWorkbooks/`
- `Peth.xlsx` -> `webforms/App_Data/SourceWorkbooks/`
- `Mandai Receipts Export.xlsx` -> `webforms/docs/`
- `receipts_export_page_1.xlsx` -> `webforms/docs/`
- `shreyash market data.xlsx` -> `webforms/docs/`
- Marathi Gale/Ota count and collection clerk workbook -> `webforms/docs/`
- Marathi collection servant email workbook -> `webforms/docs/`

SHA256 verification passed for all seven workbooks. Original filenames, Marathi filenames, worksheet names, formulas, formatting, and workbook content were preserved.

Operational source workbooks:

- `Market-2-04-11-2025.xlsx`
- `Peth.xlsx`

Historical/reference workbooks:

- `Mandai Receipts Export.xlsx`
- `receipts_export_page_1.xlsx`
- `shreyash market data.xlsx`
- Marathi Gale/Ota count and collection clerk workbook
- Marathi collection servant email workbook

Historical/reference workbooks are not automatically imported.

## SQL synchronization

Source SQL scripts were synchronized to `webforms/database/`.

Added:

- `hawker_fixed_pricing.sql`

Controlled source merge:

- `centralized_receipt_admin.sql`
- `hawker_receipt_qr_verification.sql`
- `schema.sql`

Destination mobile API migrations remain under the target repository root `database/migrations/` and were not overwritten:

- `20261215_receipt_request_idempotency.sql`
- `20261229_mobile_refresh_tokens.sql`

No SQL script was automatically executed by this integration. Database deployment requires controlled review and execution.

## Documentation and assets

Source documentation and assets were synchronized. Destination-specific integration documentation was preserved.

Destination-specific docs under `webforms/docs/` remain authoritative for combined-repository paths, protected workbook locations, and mobile/API integration notes. Source latest deployment documentation was reviewed, but destination-specific integration documentation was retained where it conflicts.

Source assets copied:

- Receipt PDFs
- ERD/DFD PNGs
- SMC presentation
- SMC PNG
- WhatsApp image
- Receipt HTML
- Marathi/English Excel workbooks

## Conflict resolution

Destination-specific mobile/API adaptations were preserved:

- `dbo.New_Receipts` receipt persistence
- Singular `dbo.Payment` transaction handling
- Mobile API receipt creation/retrieval
- Receipt financial summaries
- PTN validation and lookup
- Partial-payment functionality
- Payment transaction references
- Receipt numbering and financial-year handling
- QR/PDF verification
- Existing authorization and audit logging

Payment-reference fallbacks were reapplied to Web Forms receipt detail/PDF/verification queries:

- `ReceiptId=r.ReceiptId OR TransactionReference=r.ReceiptNumber`

The fallback is used for mobile API transactions that have `ReceiptId` null and `TransactionReference=ReceiptNumber`.

## Validation

Web Forms:

- Release rebuild succeeded with exit code 0.
- Build output: `webforms/bin/MandaiSystem.WebForms.dll`
- No build warning/error summary was emitted by `dotnet msbuild`; exit code 0.

API:

- API tests: 68 passed, 0 failed, 0 skipped.

Flutter:

- `flutter pub get`: succeeded.
- `flutter analyze`: no issues.
- `flutter test`: 37 passed.
- Android debug APK: built successfully.
- APK: `build/app/outputs/flutter-apk/app-debug.apk`

iOS:

- iOS build is unavailable on this Windows host.
- `flutter build ios` is not a recognized subcommand on Windows.
- A macOS host with Xcode is required for iOS simulator/device build and signing validation.

Database:

- All seven workbook hashes matched source.
- Database scripts were not executed automatically.
- Live payment/SMS credentials were not changed.
- No live payment/SMS was initiated.

## Remaining deployment dependencies

- Create the pull request through the manual URL after GitHub authentication is available.
- Review and execute source SQL scripts only through a controlled database deployment.
- Verify `hawker_fixed_pricing.sql` against the live database before execution.
- Verify market-code mappings and Khulijaga pricing before enabling Market-2 receipt issuance.
- Confirm the current database schema has `dbo.New_Receipts`, singular `dbo.Payment`, `dbo.RefreshTokens`, and idempotency tables.
- Run iOS build/signing validation on macOS.
- Run device end-to-end OTP, receipt, payment, PDF, and QR workflows against an approved test database.
- Do not modify live payment/SMS credentials or production settings.
