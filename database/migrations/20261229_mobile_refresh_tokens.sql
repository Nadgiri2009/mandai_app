SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
        THROW 51000, 'dbo.Users must exist before refresh tokens are enabled.', 1;

    IF OBJECT_ID(N'dbo.RefreshTokens', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.RefreshTokens (
            RefreshTokenId BIGINT IDENTITY NOT NULL
                CONSTRAINT PK_RefreshTokens PRIMARY KEY,
            Token VARCHAR(256) NOT NULL,
            UserId INT NOT NULL
                CONSTRAINT FK_RefreshTokens_Users
                FOREIGN KEY REFERENCES dbo.Users(UserId),
            IsRevoked BIT NOT NULL
                CONSTRAINT DF_RefreshTokens_IsRevoked DEFAULT (0),
            ExpiresAt DATETIME2 NOT NULL,
            CreatedAt DATETIME2 NOT NULL
                CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT SYSUTCDATETIME()
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.RefreshTokens')
          AND name = N'UX_RefreshTokens_Token'
    )
        CREATE UNIQUE INDEX UX_RefreshTokens_Token ON dbo.RefreshTokens(Token);

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.RefreshTokens')
          AND name = N'IX_RefreshTokens_ExpiresAt'
    )
        CREATE INDEX IX_RefreshTokens_ExpiresAt ON dbo.RefreshTokens(ExpiresAt);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
