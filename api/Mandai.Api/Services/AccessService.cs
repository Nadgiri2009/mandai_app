using System.Security.Claims;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public sealed class AccessService(SqlDatabase db, IConfiguration configuration)
{
    public static int UserId(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public static string Role(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role) ?? "";

    public static bool RequiresMarketAssignment(string role) =>
        role is "Market Officer";

    public static bool MayManuallyPriceOtaGale(string role) =>
        role is "SuperAdmin" or "Admin" or "Market Officer";

    public async Task<bool> CanManuallyPriceOtaGaleAsync(
        int userId,
        string role,
        CancellationToken cancellationToken)
    {
        if (!MayManuallyPriceOtaGale(role))
        {
            return false;
        }

        return await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Users u
              INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              WHERE u.UserId=@UserId AND u.IsActive=1 AND r.IsActive=1
                AND r.RoleName=@RoleName",
            command =>
            {
                command.Parameters.Add("@UserId", System.Data.SqlDbType.Int).Value = userId;
                command.Parameters.Add("@RoleName", System.Data.SqlDbType.NVarChar, 50).Value = role;
            },
            cancellationToken: cancellationToken) == 1;
    }

    public async Task<bool> IsPheriAuthorizedAsync(int userId, CancellationToken cancellationToken)
    {
        var expectedMobile = configuration["Access:PheriMobileNumber"];
        var expectedName = configuration["Access:PheriFullName"];
        if (string.IsNullOrWhiteSpace(expectedMobile) || string.IsNullOrWhiteSpace(expectedName))
        {
            return false;
        }
        return await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Users
              WHERE UserId=@UserId AND IsActive=1 AND MobileNumber=@Mobile
                AND LTRIM(RTRIM(FullName))=@FullName",
            command =>
            {
                command.Parameters.Add("@UserId", System.Data.SqlDbType.Int).Value = userId;
                command.Parameters.Add("@Mobile", System.Data.SqlDbType.VarChar, 10).Value = expectedMobile;
                command.Parameters.Add("@FullName", System.Data.SqlDbType.NVarChar, 150).Value = expectedName.Trim();
            }, cancellationToken: cancellationToken) == 1;
    }

    public async Task<bool> CanViewTypeAsync(
        ClaimsPrincipal user,
        string typeName,
        CancellationToken cancellationToken)
    {
        var type = typeName.Trim().ToLowerInvariant();
        if (type is "ota" or "gale" or "khulijaga" or "hawker")
        {
            return true;
        }

        if (!IsPheriType(type))
        {
            return false;
        }

        var userId = UserId(user);
        return await IsPheriAuthorizedAsync(userId, cancellationToken) ||
            await HasReceiptPermissionAsync(user, "PheriParvana.Create", cancellationToken) ||
            await HasReceiptPermissionAsync(user, "PheriParvana.View", cancellationToken) ||
            await HasReceiptPermissionAsync(user, "PheriParvana.Print", cancellationToken);
    }

    public async Task<bool> CanCreateReceiptAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var canCreateReceipt =
            await HasPermissionAsync(user, "Receipt.Create", cancellationToken) ||
            await HasReceiptPermissionAsync(user, "PheriParvana.Create", cancellationToken);
        if (!canCreateReceipt ||
            !await HasPermissionAsync(user, "Payment.Create", cancellationToken) ||
            !await HasPermissionAsync(user, "Payment.View", cancellationToken))
        {
            return false;
        }

        return await HasPermissionAsync(user, "Market.View", cancellationToken) ||
            await HasPermissionAsync(user, "Market.Manage", cancellationToken);
    }

    public static bool IsPheriType(string type) =>
        type.Trim().ToLowerInvariant() is "receipt" or "pheri parvana" or "feri parvana";

    public async Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permission,
        CancellationToken cancellationToken)
    {
        var userId = UserId(user);
        var role = Role(user);
        if (role == "SuperAdmin" || ((role is "Admin") && permission.StartsWith("Master.", StringComparison.Ordinal)))
        {
            return true;
        }
        return await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Users u
              INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              INNER JOIN dbo.RolePermissions rp ON rp.RoleId=u.RoleId
              INNER JOIN dbo.Permissions p ON p.PermissionId=rp.PermissionId
              WHERE u.UserId=@UserId AND u.IsActive=1 AND r.IsActive=1
                AND r.RoleName=@RoleName AND p.IsActive=1 AND p.PermissionCode=@Code",
            command =>
            {
                command.Parameters.Add("@UserId", System.Data.SqlDbType.Int).Value = userId;
                command.Parameters.Add("@RoleName", System.Data.SqlDbType.NVarChar, 50).Value = role;
                command.Parameters.Add("@Code", System.Data.SqlDbType.VarChar, 80).Value = permission;
            }, cancellationToken: cancellationToken) > 0;
    }

    public async Task<bool> CanAccessMarketAsync(ClaimsPrincipal user, int marketId,
        CancellationToken cancellationToken)
    {
        var canManageMarkets = await HasPermissionAsync(user, "Market.Manage", cancellationToken);
        if (!canManageMarkets &&
            !await HasPermissionAsync(user, "Market.View", cancellationToken))
        {
            return false;
        }

        if (canManageMarkets)
        {
            return true;
        }

        return await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.EmployeeMarketAssignment
              WHERE UserId=@UserId AND MarketId=@MarketId AND IsActive=1
                AND AssignedFrom<=CAST(SYSUTCDATETIME() AS DATE)
                AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE))",
            command =>
            {
                command.Parameters.Add("@UserId", System.Data.SqlDbType.Int).Value = UserId(user);
                command.Parameters.Add("@MarketId", System.Data.SqlDbType.Int).Value = marketId;
            }, cancellationToken: cancellationToken) > 0;
    }

    private async Task<bool> HasReceiptPermissionAsync(
        ClaimsPrincipal user,
        string permission,
        CancellationToken cancellationToken) =>
        await HasPermissionAsync(user, permission, cancellationToken) ||
        (permission.StartsWith("PheriParvana.", StringComparison.Ordinal) &&
         await IsPheriAuthorizedAsync(UserId(user), cancellationToken));
}
