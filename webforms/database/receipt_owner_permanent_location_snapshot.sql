SET XACT_ABORT ON;

IF DB_NAME()<>N'MandaiSystemDb'
    THROW 51040, 'This migration is restricted to MandaiSystemDb.', 1;

IF OBJECT_ID(N'dbo.New_Receipts', N'U') IS NULL
    THROW 51041, 'dbo.New_Receipts is required before this migration can run.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.New_Receipts', N'OwnerPermanentLocationSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts
            ADD OwnerPermanentLocationSnapshot NVARCHAR(500) NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
