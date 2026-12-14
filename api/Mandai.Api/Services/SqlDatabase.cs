using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public sealed class SqlDatabase(IConfiguration configuration)
{
    private readonly string _connectionString =
        configuration.GetConnectionString("MandaiDb")
        ?? throw new InvalidOperationException("ConnectionStrings:MandaiDb is required.");

    public async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    public async Task<List<T>> QueryAsync<T>(
        string sql,
        Func<SqlDataReader, T> map,
        Action<SqlCommand>? bind = null,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        var ownsConnection = connection is null;
        connection ??= await OpenAsync(cancellationToken);
        try
        {
            using var command = new SqlCommand(sql, connection, transaction);
            bind?.Invoke(command);
            using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<T>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(map(reader));
            }
            return rows;
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<int> ExecuteAsync(
        string sql,
        Action<SqlCommand>? bind = null,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        var ownsConnection = connection is null;
        connection ??= await OpenAsync(cancellationToken);
        try
        {
            using var command = new SqlCommand(sql, connection, transaction);
            bind?.Invoke(command);
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }

    public async Task<T?> ScalarAsync<T>(
        string sql,
        Action<SqlCommand>? bind = null,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null,
        CancellationToken cancellationToken = default)
        where T : struct
    {
        var ownsConnection = connection is null;
        connection ??= await OpenAsync(cancellationToken);
        try
        {
            using var command = new SqlCommand(sql, connection, transaction);
            bind?.Invoke(command);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is null or DBNull)
            {
                return default;
            }
            return (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
        }
        finally
        {
            if (ownsConnection)
            {
                await connection.DisposeAsync();
            }
        }
    }
}
