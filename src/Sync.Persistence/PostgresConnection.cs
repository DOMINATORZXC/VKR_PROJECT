using System;
using Npgsql;

namespace Sync.Persistence
{
    internal static class PostgresConnection
    {
        public static string RequireConnectionString(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("PostgreSQL connection string is required.", nameof(connectionString));
            }

            return connectionString;
        }

        public static NpgsqlConnection Open(string connectionString)
        {
            var connection = new NpgsqlConnection(RequireConnectionString(connectionString));
            connection.Open();
            return connection;
        }
    }
}
