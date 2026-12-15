SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
        THROW 51000, 'dbo.Users must exist before receipt idempotency is enabled.', 1;

    IF OBJECT_ID(N'dbo.MobileApiIdempotencyRequests', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.MobileApiIdempotencyRequests (
            UserId INT NOT NULL
                CONSTRAINT FK_MobileApiIdempotencyRequests_Users
                FOREIGN KEY REFERENCES dbo.Users(UserId),
            Operation VARCHAR(24) NOT NULL,
            IdempotencyKey VARCHAR(64) NOT NULL,
            RequestHash BINARY(32) NOT NULL,
            Status VARCHAR(20) NOT NULL,
            ResponseJson NVARCHAR(MAX) NULL,
            CreatedAt DATETIME2 NOT NULL
                CONSTRAINT DF_MobileApiIdempotencyRequests_CreatedAt
                DEFAULT SYSUTCDATETIME(),
            CONSTRAINT PK_MobileApiIdempotencyRequests
                PRIMARY KEY (UserId, Operation, IdempotencyKey),
            CONSTRAINT CK_MobileApiIdempotencyRequests_Operation
                CHECK (Operation IN ('CashReceipt', 'PaymentOrder')),
            CONSTRAINT CK_MobileApiIdempotencyRequests_Status
                CHECK (
                    (Status = 'Processing' AND ResponseJson IS NULL)
                    OR (Status = 'Completed' AND ResponseJson IS NOT NULL)
                )
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
