SET XACT_ABORT ON;

IF DB_NAME() <> N'MandaiSystemDb'
    THROW 51030, 'This migration is restricted to MandaiSystemDb.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GSTConfiguration', N'U') IS NULL
       OR OBJECT_ID(N'dbo.ReceiptTypes', N'U') IS NULL
        THROW 51031, 'The existing GSTConfiguration and ReceiptTypes tables are required.', 1;

    IF COL_LENGTH(N'dbo.GSTConfiguration', N'ReceiptTypeId') IS NULL
        EXEC(N'ALTER TABLE dbo.GSTConfiguration ADD ReceiptTypeId INT NULL;');

    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys
        WHERE parent_object_id=OBJECT_ID(N'dbo.GSTConfiguration')
          AND name=N'FK_GSTConfiguration_ReceiptTypes'
    )
        EXEC(N'ALTER TABLE dbo.GSTConfiguration WITH CHECK
            ADD CONSTRAINT FK_GSTConfiguration_ReceiptTypes
            FOREIGN KEY (ReceiptTypeId) REFERENCES dbo.ReceiptTypes(ReceiptTypeId);');

    IF OBJECT_ID(N'dbo.CK_GSTConfiguration_TypeRequiresMarket', N'C') IS NULL
        EXEC(N'ALTER TABLE dbo.GSTConfiguration WITH CHECK
            ADD CONSTRAINT CK_GSTConfiguration_TypeRequiresMarket
            CHECK (ReceiptTypeId IS NULL OR MarketId IS NOT NULL);');

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.GSTConfiguration')
          AND name=N'UX_GSTConfiguration_TypeMarketEffective'
    )
        EXEC(N'CREATE UNIQUE INDEX UX_GSTConfiguration_TypeMarketEffective
            ON dbo.GSTConfiguration(MarketId,ReceiptTypeId,EffectiveFrom)
            WHERE ReceiptTypeId IS NOT NULL;');

    DECLARE @KhulijagaCount INT =
        (SELECT COUNT(*) FROM dbo.ReceiptTypes
         WHERE LOWER(LTRIM(RTRIM(TypeName)))=N'khulijaga');
    IF @KhulijagaCount > 1
        THROW 51032, 'Duplicate Khulijaga receipt types require administrator review.', 1;

    DECLARE @ReceiptTypeId INT;
    DECLARE @Action VARCHAR(50);
    IF @KhulijagaCount = 0
    BEGIN
        INSERT INTO dbo.ReceiptTypes
            (TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount)
        VALUES (N'Khulijaga',1,NULL,NULL,NULL);
        SET @ReceiptTypeId=CONVERT(INT,SCOPE_IDENTITY());
        SET @Action='CREATE';
    END
    ELSE
    BEGIN
        SELECT @ReceiptTypeId=ReceiptTypeId FROM dbo.ReceiptTypes
        WHERE LOWER(LTRIM(RTRIM(TypeName)))=N'khulijaga';
        UPDATE dbo.ReceiptTypes SET IsActive=1 WHERE ReceiptTypeId=@ReceiptTypeId;
        SET @Action='STATUS_CHANGE';
    END;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.AuditLogs
        WHERE EntityType='ReceiptType' AND EntityId=CONVERT(VARCHAR(50),@ReceiptTypeId)
          AND Description=N'Khulijaga receipt type activated by migration; financial rates remain unconfigured.'
    )
        INSERT INTO dbo.AuditLogs
            (UserId,UserNameSnapshot,UserRoleSnapshot,ModuleName,PageName,Action,
             EntityType,EntityId,AfterJson,Description,Success)
        VALUES
            (NULL,N'Database migration',N'System',N'Database Migration',
             N'khulijaga_receipt_configuration.sql',@Action,'ReceiptType',
             CONVERT(VARCHAR(50),@ReceiptTypeId),
             N'{"TypeName":"Khulijaga","IsActive":true,"financialRates":"not configured"}',
             N'Khulijaga receipt type activated by migration; financial rates remain unconfigured.',1);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
