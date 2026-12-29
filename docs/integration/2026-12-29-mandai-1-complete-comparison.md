# Mandai 1 to mandai_app Complete Source-to-Destination Comparison

Generated before applying source changes on the dedicated integration branch.

- Source repository: `Nadgiri2009/mandai_1`
- Source branch/commit: `main` / `f774177634b94f5afc2ddbfd135b920f286747d8`
- Destination repository: `Nadgiri2009/mandai_app`
- Destination branch/commit at integration start: `main` / `135f8f3ed422054f6773d742a84e8f34002c6c63`
- Integration branch: `integration/mandai-1-to-mandai-app-2026-12-29`
- Comparison method: complete source worktree file hashes mapped to destination Web Forms/API/mobile paths.

## Summary

- Source files inspected: 115
- Identical: 60
- Different / controlled merge required: 29
- New/missing in destination: 25
- Excluded environment/build output: 1
- Destination-only Web Forms files identified: 0

## Mapping rules

- Source `database/` -> destination `webforms/database/`
- Source `DOCX/` -> destination `webforms/docs/`
- Source `App_Data/` -> destination `webforms/App_Data/`
- Source `images/` -> destination `webforms/images/`
- Source `Styles/` -> destination `webforms/Styles/`
- Source `Properties/` -> destination `webforms/Properties/`
- Source `.github/` -> destination `.github/`
- Source `Market-2-04-11-2025.xlsx` and `Peth.xlsx` -> `webforms/App_Data/SourceWorkbooks/`
- Source root Web Forms files -> destination `webforms/`
- Source root `README.md` -> destination `webforms/README.md`
- Source `bin/` and `obj/` excluded as build output
- Destination Flutter/API/mobile files are preserved and not replaced by Web Forms source files.

## Complete source file classification

| Source file | Destination mapping | Classification | Source SHA256 prefix | Destination SHA256 prefix |
|---|---|---|---|---|
| `.github/instructions/postman-collections-post-response.instructions.md` | `.github/instructions/postman-collections-post-response.instructions.md` | New GitHub instruction file missing in destination | `9d77ebb196eacd1f` | `-` |
| `.github/instructions/postman-collections-pre-request.instructions.md` | `.github/instructions/postman-collections-pre-request.instructions.md` | New GitHub instruction file missing in destination | `73860e89a2907d4b` | `-` |
| `.github/instructions/postman-folder-post-response.instructions.md` | `.github/instructions/postman-folder-post-response.instructions.md` | New GitHub instruction file missing in destination | `54aafb9e48832959` | `-` |
| `.github/instructions/postman-folder-pre-request.instructions.md` | `.github/instructions/postman-folder-pre-request.instructions.md` | New GitHub instruction file missing in destination | `a63b1bcffff53efa` | `-` |
| `.github/instructions/postman-http-request-post-response.instructions.md` | `.github/instructions/postman-http-request-post-response.instructions.md` | New GitHub instruction file missing in destination | `179e9bba627b7ccf` | `-` |
| `.github/instructions/postman-http-request-pre-request.instructions.md` | `.github/instructions/postman-http-request-pre-request.instructions.md` | New GitHub instruction file missing in destination | `6b06398a65980054` | `-` |
| `.gitignore` | `.gitignore` | Environment-specific conflict; destination Flutter .gitignore retained | `a165f8a757e64ebe` | `77aead3374c18123` |
| `AuditLogger.cs` | `webforms/AuditLogger.cs` | Identical | `c347e8cd45dd9e1a` | `c347e8cd45dd9e1a` |
| `AuditLogs.aspx` | `webforms/AuditLogs.aspx` | Different; controlled merge required | `06e20a54d855db57` | `7d728dceee51fddf` |
| `AuditLogs.aspx.cs` | `webforms/AuditLogs.aspx.cs` | Different; controlled merge required | `44c885d4881b097e` | `e420cfd5dae9f802` |
| `AuditLogs.aspx.designer.cs` | `webforms/AuditLogs.aspx.designer.cs` | Different; controlled merge required | `122fc327a58f5cae` | `fca60bee6ef92186` |
| `ConnectionStrings.config.example` | `webforms/ConnectionStrings.config.example` | Identical | `f611bc4a76d7e371` | `f611bc4a76d7e371` |
| `Customers.aspx` | `webforms/Customers.aspx` | Identical | `e04da03b1ae68c68` | `e04da03b1ae68c68` |
| `Customers.aspx.cs` | `webforms/Customers.aspx.cs` | Identical | `23d67ce26821bd3e` | `23d67ce26821bd3e` |
| `Customers.aspx.designer.cs` | `webforms/Customers.aspx.designer.cs` | Identical | `3914531ae9e0fb73` | `3914531ae9e0fb73` |
| `Dashboard.aspx` | `webforms/Dashboard.aspx` | Identical | `15880d21f4107bfb` | `15880d21f4107bfb` |
| `Dashboard.aspx.cs` | `webforms/Dashboard.aspx.cs` | Identical | `27294c3e9f29da72` | `27294c3e9f29da72` |
| `Dashboard.aspx.designer.cs` | `webforms/Dashboard.aspx.designer.cs` | Identical | `4b48788e594ecfea` | `4b48788e594ecfea` |
| `Database.cs` | `webforms/Database.cs` | Identical | `487d3798b3ed22a9` | `487d3798b3ed22a9` |
| `database/audit_log_enhancements.sql` | `webforms/database/audit_log_enhancements.sql` | Identical | `a47f1381017ff85a` | `a47f1381017ff85a` |
| `database/bootstrap_admin.sql` | `webforms/database/bootstrap_admin.sql` | Identical | `4c8cf4b2e010368d` | `4c8cf4b2e010368d` |
| `database/centralized_receipt_admin.sql` | `webforms/database/centralized_receipt_admin.sql` | Different; controlled merge required | `d331623866942d9d` | `f61eb9eb40319013` |
| `database/gale_property_information.sql` | `webforms/database/gale_property_information.sql` | Identical | `60cd58087ca22545` | `60cd58087ca22545` |
| `database/hawker_fixed_pricing.sql` | `webforms/database/hawker_fixed_pricing.sql` | New file missing in destination | `b51b59f8aa94467f` | `-` |
| `database/hawker_receipt_qr_verification.sql` | `webforms/database/hawker_receipt_qr_verification.sql` | Different; controlled merge required | `ccb848426d15abe9` | `d4bb09f49054392f` |
| `database/khulijaga_receipt_configuration.sql` | `webforms/database/khulijaga_receipt_configuration.sql` | Identical | `e12a87d89a3aa12e` | `e12a87d89a3aa12e` |
| `database/market2_master.sql` | `webforms/database/market2_master.sql` | Identical | `270831aaa11d58c6` | `270831aaa11d58c6` |
| `database/merged_receipts_app_binding.sql` | `webforms/database/merged_receipts_app_binding.sql` | Identical | `392d3e55c89c2ee2` | `392d3e55c89c2ee2` |
| `database/ota_gale_parvana_configuration.sql` | `webforms/database/ota_gale_parvana_configuration.sql` | Identical | `2d0d2259a258707e` | `2d0d2259a258707e` |
| `database/otp_sms_rate_limit.sql` | `webforms/database/otp_sms_rate_limit.sql` | Identical | `5cac8a6f3281340c` | `5cac8a6f3281340c` |
| `database/pending_online_receipts.sql` | `webforms/database/pending_online_receipts.sql` | Identical | `9d50d6e9e0207a1f` | `9d50d6e9e0207a1f` |
| `database/peth_gale_ota_masters.sql` | `webforms/database/peth_gale_ota_masters.sql` | Identical | `4892ebc7fd856e21` | `4892ebc7fd856e21` |
| `database/receipt_partial_payment.sql` | `webforms/database/receipt_partial_payment.sql` | Identical | `c7a196d9c91d7cdc` | `c7a196d9c91d7cdc` |
| `database/receipt_settlement.sql` | `webforms/database/receipt_settlement.sql` | Identical | `97472d6ccb1e62ff` | `97472d6ccb1e62ff` |
| `database/receipt_sms_pdf.sql` | `webforms/database/receipt_sms_pdf.sql` | Identical | `1a68753462dfb2db` | `1a68753462dfb2db` |
| `database/schema.sql` | `webforms/database/schema.sql` | Different; controlled merge required | `7ffce79411840ac8` | `735382985d496701` |
| `DATABASE_MIGRATION.sql` | `webforms/DATABASE_MIGRATION.sql` | Different; controlled merge required | `77fc3d2e3b061961` | `1662ae55677b23fc` |
| `Default.aspx` | `webforms/Default.aspx` | Identical | `7eb73e61b0fce151` | `7eb73e61b0fce151` |
| `Default.aspx.cs` | `webforms/Default.aspx.cs` | Identical | `4395451b687045a3` | `4395451b687045a3` |
| `DOCX/2026-12-21-peth-gale-ota-receipt-enhancement.md` | `webforms/docs/2026-12-21-peth-gale-ota-receipt-enhancement.md` | Different; controlled merge required | `80c07ad7d599ad0b` | `10a4c0eac7a51549` |
| `DOCX/DATABASE_27_TABLE_TARGET.md` | `webforms/docs/DATABASE_27_TABLE_TARGET.md` | Identical | `5f50bbaff03a3748` | `5f50bbaff03a3748` |
| `DOCX/DATABASE_BEFORE_AFTER_COMPARISON.md` | `webforms/docs/DATABASE_BEFORE_AFTER_COMPARISON.md` | Different; controlled merge required | `53d2f434d3a345c8` | `6f121a333f1f2253` |
| `DOCX/DATABASE_CONSOLIDATION_PLAN.md` | `webforms/docs/DATABASE_CONSOLIDATION_PLAN.md` | Different; controlled merge required | `0eef022f0527c0e9` | `39e346677787f814` |
| `DOCX/DATABASE_CURRENT_ANALYSIS.md` | `webforms/docs/DATABASE_CURRENT_ANALYSIS.md` | Different; controlled merge required | `d247f5929e48c449` | `ab72d4df53055f00` |
| `DOCX/DATABASE_MIGRATION_VALIDATION.md` | `webforms/docs/DATABASE_MIGRATION_VALIDATION.md` | Different; controlled merge required | `0c7970a05ea41b37` | `6767d632d61550b5` |
| `DOCX/DEPLOYMENT.md` | `webforms/docs/DEPLOYMENT.md` | Different; controlled merge required | `59c358f19496958f` | `f01c312767725099` |
| `DOCX/Mandai Receipt-1.pdf` | `webforms/docs/Mandai Receipt-1.pdf` | New source workbook/document/asset missing in destination docs | `677a29c7f6813d6c` | `-` |
| `DOCX/Mandai Receipt.pdf` | `webforms/docs/Mandai Receipt.pdf` | New source workbook/document/asset missing in destination docs | `746fe2ea3a245e5d` | `-` |
| `DOCX/Mandai Receipts Export.xlsx` | `webforms/docs/Mandai Receipts Export.xlsx` | New source workbook/document/asset missing in destination docs | `12044f7ac02387e9` | `-` |
| `DOCX/Mandai_System_DFD.png` | `webforms/docs/Mandai_System_DFD.png` | New source workbook/document/asset missing in destination docs | `145df5089ce8f57f` | `-` |
| `DOCX/Mandai_System_ERD.png` | `webforms/docs/Mandai_System_ERD.png` | New source workbook/document/asset missing in destination docs | `3bd476b5872dbf93` | `-` |
| `DOCX/mr.pdf` | `webforms/docs/mr.pdf` | New source workbook/document/asset missing in destination docs | `019ef4fe54be19aa` | `-` |
| `DOCX/Pheri Parvana.pdf` | `webforms/docs/Pheri Parvana.pdf` | New source workbook/document/asset missing in destination docs | `577f84d269a8791f` | `-` |
| `DOCX/README.md` | `webforms/docs/README.md` | Different; controlled merge required | `616623f7f35b90e4` | `e823ea02dc50132c` |
| `DOCX/receipt_new.html` | `webforms/docs/receipt_new.html` | New source workbook/document/asset missing in destination docs | `94a80d4e9f2b2966` | `-` |
| `DOCX/receipts_export_page_1.xlsx` | `webforms/docs/receipts_export_page_1.xlsx` | New source workbook/document/asset missing in destination docs | `bc6c9e73cf7d091a` | `-` |
| `DOCX/Shreyash Mandai Receipt.pdf` | `webforms/docs/Shreyash Mandai Receipt.pdf` | New source workbook/document/asset missing in destination docs | `74288f5290d7b83f` | `-` |
| `DOCX/shreyash market data.xlsx` | `webforms/docs/shreyash market data.xlsx` | New source workbook/document/asset missing in destination docs | `ee3b86bf3747d6b3` | `-` |
| `DOCX/SMC Mandai System.pptx` | `webforms/docs/SMC Mandai System.pptx` | New source workbook/document/asset missing in destination docs | `b27f170709b7a74a` | `-` |
| `DOCX/SMC.png` | `webforms/docs/SMC.png` | New source workbook/document/asset missing in destination docs | `ae3d75bac0f785e2` | `-` |
| `DOCX/WhatsApp Image 2026-08-24 at 11.37.02 AM.jpeg` | `webforms/docs/WhatsApp Image 2026-08-24 at 11.37.02 AM.jpeg` | New source workbook/document/asset missing in destination docs | `d91b22f8e72819fb` | `-` |
| `DOCX/मंडई विभागाकडील गाळे व ओटांची एकूण संख्या व वसुली क्लार्क.xlsx` | `webforms/docs/मंडई विभागाकडील गाळे व ओटांची एकूण संख्या व वसुली क्लार्क.xlsx` | New source workbook/document/asset missing in destination docs | `3e7bf4bd83ddb80e` | `-` |
| `DOCX/मंडई विभागाकडील वसूली सेवकांचे ई-मेल आयडी.xlsx` | `webforms/docs/मंडई विभागाकडील वसूली सेवकांचे ई-मेल आयडी.xlsx` | New source workbook/document/asset missing in destination docs | `008416af43279e1f` | `-` |
| `ExcelMasterService.cs` | `webforms/ExcelMasterService.cs` | Different; controlled merge required | `13f4590f093138f7` | `48e342853f93a52b` |
| `Global.asax` | `webforms/Global.asax` | Identical | `e793d4d9bbef76f9` | `e793d4d9bbef76f9` |
| `images/Mandai_System_DFD.png` | `webforms/images/Mandai_System_DFD.png` | Identical | `145df5089ce8f57f` | `145df5089ce8f57f` |
| `images/Mandai_System_ERD.png` | `webforms/images/Mandai_System_ERD.png` | Identical | `3bd476b5872dbf93` | `3bd476b5872dbf93` |
| `Integrations.cs` | `webforms/Integrations.cs` | Identical | `f30f6b1d6b088698` | `f30f6b1d6b088698` |
| `Login.aspx` | `webforms/Login.aspx` | Identical | `6e94be24004e6f93` | `6e94be24004e6f93` |
| `Login.aspx.cs` | `webforms/Login.aspx.cs` | Identical | `12cb2d7b342c4a10` | `12cb2d7b342c4a10` |
| `Login.aspx.designer.cs` | `webforms/Login.aspx.designer.cs` | Identical | `d5471542bfa8df77` | `d5471542bfa8df77` |
| `MandaiWebForms.csproj` | `webforms/MandaiWebForms.csproj` | Different; controlled merge required | `f6200eade154bfb6` | `76acb68ac91949c2` |
| `Market-2-04-11-2025.xlsx` | `webforms/App_Data/SourceWorkbooks/Market-2-04-11-2025.xlsx` | New operational workbook missing in destination protected location | `1de4fa66177fcece` | `-` |
| `MasterData.aspx` | `webforms/MasterData.aspx` | Different; controlled merge required | `f4ae8594e136a14c` | `571174f01b62fac3` |
| `MasterData.aspx.cs` | `webforms/MasterData.aspx.cs` | Different; controlled merge required | `9b9ef571a7173719` | `8baafa59c0b6b435` |
| `MasterData.aspx.designer.cs` | `webforms/MasterData.aspx.designer.cs` | Different; controlled merge required | `23f68d2c636030a7` | `f6e55e11992f6eed` |
| `Masters.aspx` | `webforms/Masters.aspx` | Identical | `a1ea46398934995e` | `a1ea46398934995e` |
| `Masters.aspx.cs` | `webforms/Masters.aspx.cs` | Different; controlled merge required | `5815ef4d5a911297` | `b937569be46594f0` |
| `Masters.aspx.designer.cs` | `webforms/Masters.aspx.designer.cs` | Identical | `4ef0883404ff10da` | `4ef0883404ff10da` |
| `NewReceipt.aspx` | `webforms/NewReceipt.aspx` | Different; controlled merge required | `5287c003d314a33f` | `3a05e586726f3301` |
| `NewReceipt.aspx.cs` | `webforms/NewReceipt.aspx.cs` | Different; controlled merge required | `c11ad07c8a681127` | `87a457504b046939` |
| `NewReceipt.aspx.designer.cs` | `webforms/NewReceipt.aspx.designer.cs` | Identical | `aa972f7b4502ebb6` | `aa972f7b4502ebb6` |
| `packages.config` | `webforms/packages.config` | Identical | `1ddfc9eb2f9f4a75` | `1ddfc9eb2f9f4a75` |
| `Peth.xlsx` | `webforms/App_Data/SourceWorkbooks/Peth.xlsx` | New operational workbook missing in destination protected location | `de5cbc736e16933c` | `-` |
| `Properties/AssemblyInfo.cs` | `webforms/Properties/AssemblyInfo.cs` | Identical | `606d2361be0a0412` | `606d2361be0a0412` |
| `ReceiptDetail.aspx` | `webforms/ReceiptDetail.aspx` | Identical | `773c2455c3c0152f` | `773c2455c3c0152f` |
| `ReceiptDetail.aspx.cs` | `webforms/ReceiptDetail.aspx.cs` | Different; controlled merge required | `0fdca6d035d3b1a8` | `d1ac65edbe48f780` |
| `ReceiptDetail.aspx.designer.cs` | `webforms/ReceiptDetail.aspx.designer.cs` | Identical | `70ba0c9785d6acf2` | `70ba0c9785d6acf2` |
| `ReceiptFieldConfiguration.aspx` | `webforms/ReceiptFieldConfiguration.aspx` | Identical | `b165ac0bb06bce60` | `b165ac0bb06bce60` |
| `ReceiptFieldConfiguration.aspx.cs` | `webforms/ReceiptFieldConfiguration.aspx.cs` | Identical | `0d1c540755d9d7b1` | `0d1c540755d9d7b1` |
| `ReceiptFieldConfiguration.aspx.designer.cs` | `webforms/ReceiptFieldConfiguration.aspx.designer.cs` | Identical | `4f37616de68223fc` | `4f37616de68223fc` |
| `ReceiptPdf.aspx` | `webforms/ReceiptPdf.aspx` | Identical | `a338903874901772` | `a338903874901772` |
| `ReceiptPdf.aspx.cs` | `webforms/ReceiptPdf.aspx.cs` | Different; controlled merge required | `c1ce28f45f10aaca` | `1c13685fb4f6c914` |
| `ReceiptPdfGenerator.cs` | `webforms/ReceiptPdfGenerator.cs` | Different; controlled merge required | `7e3a5de2a5e22939` | `730784e5f74c29af` |
| `Receipts.aspx` | `webforms/Receipts.aspx` | Identical | `9666904d8569b982` | `9666904d8569b982` |
| `Receipts.aspx.cs` | `webforms/Receipts.aspx.cs` | Identical | `e182665edf64e86f` | `e182665edf64e86f` |
| `Receipts.aspx.designer.cs` | `webforms/Receipts.aspx.designer.cs` | Identical | `c6c79b11d83f63ef` | `c6c79b11d83f63ef` |
| `ReceiptSmsService.cs` | `webforms/ReceiptSmsService.cs` | Identical | `ea3808a04b4e7cfb` | `ea3808a04b4e7cfb` |
| `ReceiptVerification.aspx` | `webforms/ReceiptVerification.aspx` | Identical | `7518730f1962bfd9` | `7518730f1962bfd9` |
| `ReceiptVerification.aspx.cs` | `webforms/ReceiptVerification.aspx.cs` | Identical | `eae877c41fb8b567` | `eae877c41fb8b567` |
| `ReceiptVerification.aspx.designer.cs` | `webforms/ReceiptVerification.aspx.designer.cs` | Identical | `7e66f91ea5c36b90` | `7e66f91ea5c36b90` |
| `ReceiptVerificationService.cs` | `webforms/ReceiptVerificationService.cs` | Different; controlled merge required | `07a5e0e829dca72b` | `aa79aea1a86fd5f5` |
| `Reports.aspx` | `webforms/Reports.aspx` | Identical | `8b67dc8dddd51ff2` | `8b67dc8dddd51ff2` |
| `Reports.aspx.cs` | `webforms/Reports.aspx.cs` | Identical | `111080050865d786` | `111080050865d786` |
| `Reports.aspx.designer.cs` | `webforms/Reports.aspx.designer.cs` | Identical | `a1749c694179586a` | `a1749c694179586a` |
| `RolePermissions.aspx` | `webforms/RolePermissions.aspx` | Identical | `54b39ce689cb9c5c` | `54b39ce689cb9c5c` |
| `RolePermissions.aspx.cs` | `webforms/RolePermissions.aspx.cs` | Identical | `fe3fd7450e89066b` | `fe3fd7450e89066b` |
| `RolePermissions.aspx.designer.cs` | `webforms/RolePermissions.aspx.designer.cs` | Identical | `07825305866c51a2` | `07825305866c51a2` |
| `Secrets.config.example` | `webforms/Secrets.config.example` | Identical | `fe6aba9e54539243` | `fe6aba9e54539243` |
| `Security.cs` | `webforms/Security.cs` | Identical | `c6df47f8f1188f4a` | `c6df47f8f1188f4a` |
| `Site.master` | `webforms/Site.master` | Different; controlled merge required | `5896879152bbab8b` | `925c4f4b03cd155b` |
| `Site.master.cs` | `webforms/Site.master.cs` | Identical | `57a8f3f8aeb05075` | `57a8f3f8aeb05075` |
| `Site.master.designer.cs` | `webforms/Site.master.designer.cs` | Identical | `13159b231560e155` | `13159b231560e155` |
| `Styles/site.css` | `webforms/Styles/site.css` | Different; controlled merge required | `4bcae9329b0a2e38` | `3b13382e37aad815` |
| `Web.config` | `webforms/Web.config` | Different; controlled merge required | `e4b769515c763704` | `aa0c068ebc542415` |

## Destination-only Web Forms files

These files exist in the destination Web Forms tree but are not represented by the source worktree mapping. They require preservation or explicit disposition.


## Required integration actions

1. Apply source changes to Web Forms files marked `Different; controlled merge required`, preserving destination-specific mobile/API adaptations.
2. Add files marked `New file missing in destination` and `New source workbook/document/asset missing in destination docs`.
3. Copy the two operational workbooks to `webforms/App_Data/SourceWorkbooks/` and verify hashes.
4. Copy the five DOCX workbooks to `webforms/docs/` as historical/reference assets; do not auto-import them.
5. Synchronize source SQL scripts to `webforms/database/` without overwriting destination mobile API migrations.
6. Preserve destination-only mobile/API integration files and database migrations.
7. Re-run complete comparison after integration and account for every source file.
