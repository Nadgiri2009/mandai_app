using System.Data;
using Mandai.Api.Models;
using Mandai.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    SqlDatabase db,
    OtpService otpService,
    TokenService tokens,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("request-otp")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RequestOtp(RequestOtpRequest request, CancellationToken cancellationToken)
    {
        var mobile = OtpService.NormalizeMobile(request.MobileNumber);
        if (mobile.Length != 10)
        {
            return BadRequest(new ApiError("invalid_mobile", "Enter a valid 10-digit mobile number."));
        }
        try
        {
            var developmentOtp = await otpService.RequestAsync(
                mobile, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
            if (developmentOtp is not null)
                return Accepted(new
                {
                    message = "Development OTP created. It expires in five minutes.",
                    developmentOtp
                });
            return Accepted(new { message = "If an active account exists, an OTP may be sent." });
        }
        catch (OtpRateLimitException)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new ApiError("otp_rate_limited", "Too many OTP requests. Try again later."));
        }
        catch (OtpDevelopmentLoopbackException)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiError("development_otp_local_only", "Development OTP is only available to local requests."));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not configured", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("otp_delivery_unavailable", "OTP delivery is not configured."));
        }
        catch (OtpDeliveryException ex)
        {
            logger.LogWarning("OTP delivery failed ({ExceptionType}).", ex.GetType().Name);
            return StatusCode(StatusCodes.Status502BadGateway,
                new ApiError("otp_delivery_failed", "The OTP provider could not deliver the sign-in code."));
        }
    }

    [HttpPost("verify-otp")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyOtp(VerifyOtpRequest request, CancellationToken cancellationToken)
    {
        var mobile = OtpService.NormalizeMobile(request.MobileNumber);
        if (mobile.Length != 10 || request.Otp.Length != 6 || !request.Otp.All(char.IsDigit))
        {
            return BadRequest(new ApiError("invalid_otp", "Mobile number or OTP format is invalid."));
        }

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var otpRows = await db.QueryAsync<(long Id, string Hash, int Attempts)>(
            @"SELECT TOP (1) OtpId,OtpHash,Attempts FROM dbo.OtpRequests WITH (UPDLOCK,HOLDLOCK)
              WHERE MobileNumber=@Mobile AND ConsumedAt IS NULL AND ExpiresAt>SYSUTCDATETIME()
              ORDER BY OtpId DESC",
            reader => (reader.GetInt64(0), reader.GetString(1), reader.GetInt32(2)),
            command => command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile,
            connection, transaction, cancellationToken);
        if (otpRows.Count == 0 || otpRows[0].Attempts >= 3)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Unauthorized(new ApiError("otp_invalid", "The code is invalid or expired."));
        }
        var otpRow = otpRows[0];
        if (!TokenService.VerifyOtp(otpRow.Hash, request.Otp))
        {
            await db.ExecuteAsync(
                "UPDATE dbo.OtpRequests SET Attempts=Attempts+1 WHERE OtpId=@Id AND Attempts<3",
                command => command.Parameters.Add("@Id", SqlDbType.BigInt).Value = otpRow.Id,
                connection, transaction, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Unauthorized(new ApiError("otp_invalid", "The code is invalid or expired."));
        }

        await db.ExecuteAsync(
            "UPDATE dbo.OtpRequests SET ConsumedAt=SYSUTCDATETIME() WHERE OtpId=@Id",
            command => command.Parameters.Add("@Id", SqlDbType.BigInt).Value = otpRow.Id,
            connection, transaction, cancellationToken);
        var userRows = await db.QueryAsync<(int Id, int Serial, string Name, string Mobile, string Role)>(
            @"SELECT u.UserId,u.EmployeeSerialNo,u.FullName,u.MobileNumber,r.RoleName
              FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              WHERE u.MobileNumber=@Mobile AND u.IsActive=1 AND r.IsActive=1",
            reader => (reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4)),
            command => command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile,
            connection, transaction, cancellationToken);
        if (userRows.Count == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return Unauthorized(new ApiError("account_inactive", "No active account is registered for this number."));
        }

        var user = userRows[0];
        await db.ExecuteAsync(
            "UPDATE dbo.Users SET LastLoginAt=SYSUTCDATETIME() WHERE UserId=@Id",
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = user.Id,
            connection, transaction, cancellationToken);
        await db.ExecuteAsync(
            @"INSERT INTO dbo.LoginHistory(UserId,MobileNumber,Success,IPAddress,DeviceInfo)
              VALUES(@Id,@Mobile,1,@Ip,@Device)",
            command =>
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = user.Id;
                command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = user.Mobile;
                command.Parameters.Add("@Ip", SqlDbType.VarChar, 45).Value =
                    (object?)HttpContext.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value;
                command.Parameters.Add("@Device", SqlDbType.NVarChar, 300).Value =
                    (object?)Request.Headers.UserAgent.ToString() ?? DBNull.Value;
            }, connection, transaction, cancellationToken);

        var result = await BuildResponseAsync(user.Id, user.Serial, user.Name, user.Mobile, user.Role,
            connection, transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var rows = await db.QueryAsync<(int Id, int Serial, string Name, string Mobile, string Role)>(
            @"SELECT u.UserId,u.EmployeeSerialNo,u.FullName,u.MobileNumber,r.RoleName
              FROM dbo.RefreshTokens t WITH (UPDLOCK,HOLDLOCK)
              INNER JOIN dbo.Users u ON u.UserId=t.UserId
              INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              WHERE t.Token=@Hash AND t.IsRevoked=0 AND t.ExpiresAt>SYSUTCDATETIME()
                AND u.IsActive=1 AND r.IsActive=1",
            reader => (reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), reader.GetString(3), reader.GetString(4)),
            command => command.Parameters.Add("@Hash", SqlDbType.VarChar, 256).Value =
                TokenService.HashRefreshToken(request.RefreshToken),
            connection, transaction, cancellationToken);
        if (rows.Count == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Unauthorized(new ApiError("refresh_invalid", "The refresh token is invalid or expired."));
        }
        var user = rows[0];
        await db.ExecuteAsync(
            "UPDATE dbo.RefreshTokens SET IsRevoked=1 WHERE Token=@Hash",
            command => command.Parameters.Add("@Hash", SqlDbType.VarChar, 256).Value =
                TokenService.HashRefreshToken(request.RefreshToken),
            connection, transaction, cancellationToken);
        var result = await BuildResponseAsync(user.Id, user.Serial, user.Name, user.Mobile, user.Role,
            connection, transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken cancellationToken)
    {
        var id = AccessService.UserId(User);
        await db.ExecuteAsync(
            "UPDATE dbo.RefreshTokens SET IsRevoked=1 WHERE Token=@Hash AND UserId=@UserId",
            command =>
            {
                command.Parameters.Add("@Hash", SqlDbType.VarChar, 256).Value =
                    TokenService.HashRefreshToken(request.RefreshToken);
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = id;
            }, cancellationToken: cancellationToken);
        return NoContent();
    }

    private async Task<TokenResponse> BuildResponseAsync(int userId, int employeeSerialNo, string fullName,
        string mobileNumber, string role, SqlConnection connection, SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var permissions = await db.QueryAsync<string>(
            @"SELECT p.PermissionCode FROM dbo.RolePermissions rp
              INNER JOIN dbo.Permissions p ON p.PermissionId=rp.PermissionId
              INNER JOIN dbo.Roles r ON r.RoleId=rp.RoleId
              WHERE r.RoleName=@Role AND r.IsActive=1 AND p.IsActive=1
              ORDER BY p.PermissionCode",
            reader => reader.GetString(0),
            command => command.Parameters.Add("@Role", SqlDbType.NVarChar, 50).Value = role,
            connection, transaction, cancellationToken);
        var assignedMarkets = await db.QueryAsync<AssignedMarketDto>(
            @"SELECT m.MarketId,m.MarketName,ema.IsPrimary
              FROM dbo.EmployeeMarketAssignment ema
              INNER JOIN dbo.Markets m ON m.MarketId=ema.MarketId
              WHERE ema.UserId=@UserId AND ema.IsActive=1
                AND (ema.AssignedTo IS NULL OR ema.AssignedTo>=CAST(SYSUTCDATETIME() AS DATE))
              ORDER BY ema.IsPrimary DESC,m.MarketName",
            reader => new AssignedMarketDto(reader.GetInt32(0), reader.GetString(1), reader.GetBoolean(2)),
            command => command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId,
            connection, transaction, cancellationToken);
        var result = tokens.Issue(userId, employeeSerialNo, fullName, role);
        await db.ExecuteAsync(
            @"INSERT INTO dbo.RefreshTokens(Token,UserId,IsRevoked,ExpiresAt)
              VALUES(@Hash,@UserId,0,DATEADD(DAY,30,SYSUTCDATETIME()))",
            command =>
            {
                command.Parameters.Add("@Hash", SqlDbType.VarChar, 256).Value =
                    TokenService.HashRefreshToken(result.RefreshToken);
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            }, connection, transaction, cancellationToken);
        return result with
        {
            User = new AuthenticatedUserDto(userId, employeeSerialNo, fullName, mobileNumber,
                role, permissions, assignedMarkets)
        };
    }
}
