# Database Migrations

## Migration file

`database/migrations/20261215_mobile_api_support.sql` is an additive,
transaction-wrapped, rerunnable migration for an existing Mandai database. It:

- Adds `EmployeeMarketAssignment.IsActive` with existing rows defaulted to
  active and `IsPrimary` defaulted to false, only when either column is absent.
- Creates `ReceiptDownloadTokens`, `ReceiptSmsNotifications`, and
  `PendingReceiptPayments` only when each table is absent.
- Adds the existing `Receipt.SmsResend` permission and grants it only to
  existing `SuperAdmin`, `Admin`, and `Market Officer` roles when the grant is
  not already present.

Existing assignment, receipt, payment, customer, and audit records are not
deleted or rewritten. The migration does not add a filtered unique assignment
index because existing duplicate assignments must be reviewed before imposing
that constraint. It does not fabricate assignment creation/update timestamps.

## Assignment schema finding

The reference `database/schema.sql` creates `EmployeeMarketAssignment` without
`IsActive` or `IsPrimary` in its initial DDL, then adds both in a later section
of the same full schema script. Thus a fresh database created by running the
entire script gets those columns; a pre-existing database that only received
the initial DDL does not. Current API queries use both columns. The
incremental migration above handles that older state without discarding rows.

## Safe rollout

1. Confirm the exact server/database and whether it is an approved development
   or test database. Do not use production for validation.
2. Take and verify a restorable backup; inspect the current columns, tables,
   foreign keys and existing SMS permission grants.
3. Review the script with the database owner and apply it once to a disposable
   test copy first. Stop if existing support tables have a different shape.
4. Run read-only schema checks and test API reads/writes against that test
   copy. Verify existing assignments remain and default to active.
5. Production application requires separate explicit approval and a tested
   rollback/restore plan. No migration was executed during this task.

## Verification limitation

No SQL Server connection was registered for schema inspection in this
session. The existing workspace documentation records a prior read-only check
that found the two PDF/SMS tables missing, but the target must be rechecked
before applying this migration. No production schema or data was changed.
