using System.Data;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public sealed class OtpService(
    SqlDatabase db,
    IConfiguration configuration,
    IHttpClientFactory clients,
    IHostEnvironment environment)
{
    public async Task<string?> RequestAsync(string mobile, string? ipAddress,
        CancellationToken cancellationToken)
    {
        var developmentOtpEnabled = environment.IsDevelopment() &&
            configuration.GetValue<bool>("Auth:EnableDevelopmentOtp");
        if (developmentOtpEnabled)
        {
            var allowedMobile = NormalizeMobile(configuration["Auth:DevelopmentOtpMobileNumber"] ?? string.Empty);
            if (allowedMobile.Length != 10)
                throw new InvalidOperationException("Development OTP account is not configured.");
            if (!string.Equals(mobile, allowedMobile, StringComparison.Ordinal))
                return null;
            if (!IsLoopback(ipAddress))
                throw new OtpDevelopmentLoopbackException();
        }

        var sender = configuration["Sms:Sender"];
        var userId = configuration["Sms:UserId"];
        var password = configuration["Sms:Password"];
        var appId = configuration["Sms:AppId"];
        var dltTemplateId = configuration["Sms:DltTemplateId"];
        if (!developmentOtpEnabled &&
            new[] { sender, userId, password, appId, dltTemplateId }.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("SMS delivery is not configured.");
        }

        var activeUser = await db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Users WHERE MobileNumber=@Mobile AND IsActive=1",
            command => command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile,
            cancellationToken: cancellationToken);
        if (activeUser == 0)
        {
            return null;
        }

        var otp = (RandomNumberGenerator.GetInt32(0, 1_000_000)).ToString("D6");
        long otpId;
        await using (var connection = await db.OpenAsync(cancellationToken))
        await using (var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken))
        {
            var count = await db.QueryAsync<(int Count, bool Cooldown)>(
                @"SELECT COUNT(*) AS RequestCount,
                    CONVERT(bit, CASE WHEN MAX(CreatedAt)>=DATEADD(SECOND,-60,SYSUTCDATETIME()) THEN 1 ELSE 0 END) AS Cooldown
                  FROM dbo.OtpRequests WITH (UPDLOCK,HOLDLOCK)
                  WHERE MobileNumber=@Mobile AND CreatedAt>=DATEADD(MINUTE,-15,SYSUTCDATETIME())",
                reader => (reader.GetInt32(0), reader.GetBoolean(1)),
                command => command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile,
                connection, transaction, cancellationToken);
            if (count[0].Cooldown || count[0].Count >= 3)
            {
                throw new OtpRateLimitException();
            }

            if (!string.IsNullOrWhiteSpace(ipAddress))
            {
                var ipCount = await db.ScalarAsync<int>(
                    @"SELECT COUNT(*) FROM dbo.OtpRequests WITH (UPDLOCK,HOLDLOCK)
                      WHERE RequestIp=@Ip AND CreatedAt>=DATEADD(HOUR,-1,SYSUTCDATETIME())",
                    command =>
                    {
                        command.Parameters.Add("@Ip", SqlDbType.VarChar, 45).Value = ipAddress;
                    }, connection, transaction, cancellationToken);
                if (ipCount >= 10)
                {
                    throw new OtpRateLimitException();
                }
            }

            otpId = await db.ScalarAsync<long>(
                @"INSERT INTO dbo.OtpRequests(MobileNumber,OtpHash,ExpiresAt,Attempts,RequestIp)
                  VALUES(@Mobile,@Hash,DATEADD(MINUTE,5,SYSUTCDATETIME()),0,@Ip);
                  SELECT CONVERT(bigint,SCOPE_IDENTITY());",
                command =>
                {
                    command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                    command.Parameters.Add("@Hash", SqlDbType.VarChar, 200).Value = TokenService.HashOtp(otp);
                    command.Parameters.Add("@Ip", SqlDbType.VarChar, 45).Value =
                        (object?)ipAddress ?? DBNull.Value;
                }, connection, transaction, cancellationToken) ?? 0;
            await transaction.CommitAsync(cancellationToken);
        }

        if (developmentOtpEnabled)
            return otp;

        try
        {
            var values = new Dictionary<string, string>
            {
                ["appid"] = appId!,
                ["userId"] = userId!,
                ["pass"] = password!,
                ["contenttype"] = "1",
                ["from"] = sender!,
                ["to"] = "91" + mobile,
                ["text"] = $"Mandai sign-in code: {otp}. Never share it. Mandai staff will never ask for it.",
                ["alert"] = "1",
                ["selfid"] = "true",
                ["dlrreq"] = "true",
                ["dtm"] = dltTemplateId!
            };
            using var content = new FormUrlEncodedContent(values);
            var endpoint = configuration["Sms:Endpoint"] ??
                "https://push3.aclgateway.com/servlet/com.aclwireless.pushconnectivity.listeners.TextListener";
            using var response = await clients.CreateClient(nameof(OtpService))
                .PostAsync(endpoint, content, cancellationToken);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new OtpDeliveryException("SMS provider rejected the OTP request.");
            }
        }
        catch (Exception ex)
        {
            await db.ExecuteAsync(
                "UPDATE dbo.OtpRequests SET ConsumedAt=SYSUTCDATETIME() WHERE OtpId=@Id",
                command => command.Parameters.Add("@Id", SqlDbType.BigInt).Value = otpId,
                cancellationToken: cancellationToken);
            if (ex is OperationCanceledException && cancellationToken.IsCancellationRequested)
                throw;
            if (ex is OtpDeliveryException)
                throw;
            throw new OtpDeliveryException("SMS provider request failed.", ex);
        }

        return null;
    }

    private static bool IsLoopback(string? ipAddress) =>
        IPAddress.TryParse(ipAddress, out var address) && IPAddress.IsLoopback(address);

    public static string NormalizeMobile(string value)
    {
        var digits = new string((value ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }
        return digits;
    }
}

public sealed class OtpRateLimitException : Exception;
public sealed class OtpDevelopmentLoopbackException : Exception;
public sealed class OtpDeliveryException(string message, Exception? innerException = null)
    : Exception(message, innerException);
