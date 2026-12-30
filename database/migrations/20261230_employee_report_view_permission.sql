SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRANSACTION;

DECLARE @EmployeeRoleId INT =
    (SELECT RoleId FROM dbo.Roles WHERE RoleName = 'Employee' AND IsActive = 1);
DECLARE @ReportViewPermissionId INT =
    (SELECT PermissionId FROM dbo.Permissions WHERE PermissionCode = 'Report.View' AND IsActive = 1);

IF @EmployeeRoleId IS NULL
    THROW 51000, 'The active Employee role was not found.', 1;

IF @ReportViewPermissionId IS NULL
    THROW 51001, 'The active Report.View permission was not found.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM dbo.RolePermissions WITH (UPDLOCK, HOLDLOCK)
    WHERE RoleId = @EmployeeRoleId
      AND PermissionId = @ReportViewPermissionId
)
BEGIN
    INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
    VALUES (@EmployeeRoleId, @ReportViewPermissionId);

    INSERT INTO dbo.AuditLogs (
        UserNameSnapshot, UserRoleSnapshot, ModuleName, PageName, Action,
        EntityType, EntityId, AfterJson, Description, Success
    )
    VALUES (
        N'Database migration', N'System', N'RolePermissions',
        N'employee_report_view_permission.sql', 'GRANT', 'RolePermission',
        CONCAT(@EmployeeRoleId, N':', @ReportViewPermissionId),
        N'{"role":"Employee","permission":"Report.View"}',
        N'Granted the existing Report.View permission to the existing Employee role.',
        1
    );
END;

COMMIT TRANSACTION;
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
