SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1
    FROM dbo.ReceiptTypes
    WHERE LOWER(LTRIM(RTRIM(TypeName))) = 'hawker'
)
BEGIN
    UPDATE dbo.ReceiptTypes
    SET IsActive = 1,
        FixedBaseAmount = 25.00,
        FixedCGSTAmount = 0.00,
        FixedSGSTAmount = 0.00
    WHERE LOWER(LTRIM(RTRIM(TypeName))) = 'hawker';
END
ELSE
BEGIN
    INSERT INTO dbo.ReceiptTypes
        (TypeName, IsActive, FixedBaseAmount, FixedCGSTAmount, FixedSGSTAmount)
    VALUES
        (N'Hawker', 1, 25.00, 0.00, 0.00);
END;

COMMIT TRANSACTION;
