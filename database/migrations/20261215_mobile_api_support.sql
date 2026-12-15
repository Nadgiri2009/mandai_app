SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.EmployeeMarketAssignment', N'U') IS NULL
        THROW 51000, 'dbo.EmployeeMarketAssignment must exist before this migration.', 1;

    IF COL_LENGTH(N'dbo.EmployeeMarketAssignment', N'IsActive') IS NULL
        ALTER TABLE dbo.EmployeeMarketAssignment
            ADD IsActive BIT NOT NULL
                CONSTRAINT DF_EMA_IsActive_MobileApi DEFAULT (1) WITH VALUES;

    IF COL_LENGTH(N'dbo.EmployeeMarketAssignment', N'IsPrimary') IS NULL
        ALTER TABLE dbo.EmployeeMarketAssignment
            ADD IsPrimary BIT NOT NULL
                CONSTRAINT DF_EMA_IsPrimary_MobileApi DEFAULT (0) WITH VALUES;

    IF OBJECT_ID(N'dbo.Receipts', N'U') IS NULL
        THROW 51000, 'dbo.Receipts must exist before this migration.', 1;

    IF OBJECT_ID(N'dbo.ReceiptDownloadTokens', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ReceiptDownloadTokens (
            TokenHash VARBINARY(32) NOT NULL PRIMARY KEY,
            ReceiptId BIGINT NOT NULL
                FOREIGN KEY REFERENCES dbo.Receipts(ReceiptId),
            ExpiresAt DATETIME2 NOT NULL,
            CreatedAt DATETIME2 NOT NULL
                CONSTRAINT DF_ReceiptDownloadTokens_CreatedAt_MobileApi
                DEFAULT SYSUTCDATETIME(),
            LastDownloadedAt DATETIME2 NULL
        );

        CREATE INDEX IX_ReceiptDownloadTokens_Receipt
            ON dbo.ReceiptDownloadTokens(ReceiptId, ExpiresAt);
    END;

    IF OBJECT_ID(N'dbo.ReceiptSmsNotifications', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ReceiptSmsNotifications (
            NotificationId BIGINT IDENTITY PRIMARY KEY,
            ReceiptId BIGINT NOT NULL
                FOREIGN KEY REFERENCES dbo.Receipts(ReceiptId),
            NotificationType VARCHAR(20) NOT NULL,
            MobileNumber VARCHAR(10) NOT NULL,
            Status VARCHAR(20) NOT NULL,
            ProviderResponse NVARCHAR(1000) NULL,
            CreatedAt DATETIME2 NOT NULL
                CONSTRAINT DF_ReceiptSmsNotifications_CreatedAt_MobileApi
                DEFAULT SYSUTCDATETIME(),
            SentAt DATETIME2 NULL,
            CONSTRAINT CK_ReceiptSmsNotifications_Type_MobileApi
                CHECK (NotificationType IN ('Paid', 'Resend')),
            CONSTRAINT CK_ReceiptSmsNotifications_Status_MobileApi
                CHECK (Status IN ('Sending', 'Sent', 'Failed'))
        );
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.ReceiptSmsNotifications')
          AND name = N'UX_ReceiptSmsNotifications_InitialPaid'
    )
        CREATE UNIQUE INDEX UX_ReceiptSmsNotifications_InitialPaid
            ON dbo.ReceiptSmsNotifications(ReceiptId)
            WHERE NotificationType = 'Paid';

    IF OBJECT_ID(N'dbo.PendingReceiptPayments', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.PendingReceiptPayments (
            OrderId VARCHAR(100) NOT NULL PRIMARY KEY,
            UserId INT NOT NULL
                FOREIGN KEY REFERENCES dbo.Users(UserId),
            ReceiptDataJson NVARCHAR(MAX) NOT NULL,
            Status VARCHAR(20) NOT NULL
                CONSTRAINT DF_PendingReceiptPayments_Status_MobileApi
                DEFAULT 'Pending',
            ReceiptId BIGINT NULL
                FOREIGN KEY REFERENCES dbo.Receipts(ReceiptId),
            CreatedAt DATETIME2 NOT NULL
                CONSTRAINT DF_PendingReceiptPayments_CreatedAt_MobileApi
                DEFAULT SYSUTCDATETIME(),
            CompletedAt DATETIME2 NULL
        );
    END;

    IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
       OR OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
       OR OBJECT_ID(N'dbo.Roles', N'U') IS NULL
        THROW 51000, 'Role and permission tables must exist before granting SMS resend access.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.Permissions WHERE PermissionCode = 'Receipt.SmsResend'
    )
        INSERT INTO dbo.Permissions(PermissionCode, PermissionName)
        VALUES ('Receipt.SmsResend', 'Resend paid receipt SMS with PDF link');

    INSERT INTO dbo.RolePermissions(RoleId, PermissionId)
    SELECT r.RoleId, p.PermissionId
    FROM dbo.Roles r
    CROSS JOIN dbo.Permissions p
    WHERE r.RoleName IN ('SuperAdmin', 'Admin', 'Market Officer')
      AND p.PermissionCode = 'Receipt.SmsResend'
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.RolePermissions rp
          WHERE rp.RoleId = r.RoleId
            AND rp.PermissionId = p.PermissionId
      );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
