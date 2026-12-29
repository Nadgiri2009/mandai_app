using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

public static class Database
{
    public static SqlConnection OpenConnection()
    {
        var settings = ConfigurationManager.ConnectionStrings["MandaiDb"];
        if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
            throw new ConfigurationErrorsException(
                "The MandaiDb connection string is missing or empty. Configure it in ConnectionStrings.config.");

        var connection = new SqlConnection(settings.ConnectionString);
        connection.Open();
        return connection;
    }

    public static object Scalar(string sql, params SqlParameter[] parameters)
    {
        using (var connection = OpenConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            AddParameters(command, parameters);
            return command.ExecuteScalar();
        }
    }

    public static DataTable Table(string sql, params SqlParameter[] parameters)
    {
        using (var connection = OpenConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            AddParameters(command, parameters);
            using (var adapter = new SqlDataAdapter(command))
            {
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }
    }

    public static int Execute(string sql, params SqlParameter[] parameters)
    {
        using (var connection = OpenConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            AddParameters(command, parameters);
            return command.ExecuteNonQuery();
        }
    }

    private static void AddParameters(SqlCommand command, SqlParameter[] parameters)
    {
        if (parameters == null) return;

        foreach (var parameter in parameters)
            command.Parameters.Add((SqlParameter)((ICloneable)parameter).Clone());
    }
}
