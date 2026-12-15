using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public sealed record IdempotencyRecord(byte[] RequestHash, string Status, string? ResponseJson);

public interface IRequestIdempotencyService
{
    Task<IdempotencyRecord?> FindAsync(
        int userId,
        string operation,
        string key,
        SqlConnection? connection,
        SqlTransaction? transaction,
        bool lockForUpdate,
        CancellationToken cancellationToken);

    Task InsertAsync(
        int userId,
        string operation,
        string key,
        byte[] requestHash,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken);

    Task CompleteAsync(
        int userId,
        string operation,
        string key,
        byte[] requestHash,
        string responseJson,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken);
}

public sealed class RequestIdempotencyService(SqlDatabase db) : IRequestIdempotencyService
{
    public const string CashReceiptOperation = "CashReceipt";
    public const string PaymentOrderOperation = "PaymentOrder";

    private static readonly Regex ValidKey = new(
        "^[A-Za-z0-9._:-]{16,64}$",
        RegexOptions.CultureInvariant);
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static bool IsValidKey(string? key) =>
        key is not null && ValidKey.IsMatch(key);

    public static byte[] ComputeRequestHash<T>(T request) =>
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request, JsonOptions));

    public static bool MatchesRequestHash(IdempotencyRecord record, byte[] requestHash) =>
        record.RequestHash.Length == requestHash.Length &&
        CryptographicOperations.FixedTimeEquals(record.RequestHash, requestHash);

    public static string SerializeResponse<T>(T response) =>
        JsonSerializer.Serialize(response, JsonOptions);

    public static T DeserializeResponse<T>(string responseJson) =>
        JsonSerializer.Deserialize<T>(responseJson, JsonOptions)
        ?? throw new JsonException("The stored idempotency response is empty.");

    public Task<IdempotencyRecord?> FindAsync(
        int userId,
        string operation,
        string key,
        SqlConnection? connection,
        SqlTransaction? transaction,
        bool lockForUpdate,
        CancellationToken cancellationToken)
    {
        var lockHint = lockForUpdate ? " WITH (UPDLOCK,HOLDLOCK)" : "";
        return FindRecordAsync(
            userId, operation, key, connection, transaction, lockHint, cancellationToken);
    }

    private async Task<IdempotencyRecord?> FindRecordAsync(
        int userId,
        string operation,
        string key,
        SqlConnection? connection,
        SqlTransaction? transaction,
        string lockHint,
        CancellationToken cancellationToken)
    {
        var rows = await db.QueryAsync<IdempotencyRecord>(
            $@"SELECT RequestHash,Status,ResponseJson
               FROM dbo.MobileApiIdempotencyRequests{lockHint}
               WHERE UserId=@UserId AND Operation=@Operation AND IdempotencyKey=@Key",
            reader => new IdempotencyRecord(
                (byte[])reader.GetValue(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2)),
            command =>
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@Operation", SqlDbType.VarChar, 24).Value = operation;
                command.Parameters.Add("@Key", SqlDbType.VarChar, 64).Value = key;
            },
            connection,
            transaction,
            cancellationToken);
        return rows.SingleOrDefault();
    }

    public async Task InsertAsync(
        int userId,
        string operation,
        string key,
        byte[] requestHash,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        await db.ExecuteAsync(
            @"INSERT INTO dbo.MobileApiIdempotencyRequests
                (UserId,Operation,IdempotencyKey,RequestHash,Status)
              VALUES(@UserId,@Operation,@Key,@RequestHash,'Processing')",
            command =>
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@Operation", SqlDbType.VarChar, 24).Value = operation;
                command.Parameters.Add("@Key", SqlDbType.VarChar, 64).Value = key;
                command.Parameters.Add("@RequestHash", SqlDbType.Binary, 32).Value = requestHash;
            },
            connection,
            transaction,
            cancellationToken);
    }

    public async Task CompleteAsync(
        int userId,
        string operation,
        string key,
        byte[] requestHash,
        string responseJson,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var changed = await db.ExecuteAsync(
            @"UPDATE dbo.MobileApiIdempotencyRequests
              SET Status='Completed',ResponseJson=@ResponseJson
              WHERE UserId=@UserId AND Operation=@Operation AND IdempotencyKey=@Key
                AND RequestHash=@RequestHash AND Status='Processing' AND ResponseJson IS NULL",
            command =>
            {
                command.Parameters.Add("@ResponseJson", SqlDbType.NVarChar, -1).Value = responseJson;
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@Operation", SqlDbType.VarChar, 24).Value = operation;
                command.Parameters.Add("@Key", SqlDbType.VarChar, 64).Value = key;
                command.Parameters.Add("@RequestHash", SqlDbType.Binary, 32).Value = requestHash;
            },
            connection,
            transaction,
            cancellationToken);
        if (changed != 1)
            throw new InvalidOperationException("The idempotency request could not be completed.");
    }
}
