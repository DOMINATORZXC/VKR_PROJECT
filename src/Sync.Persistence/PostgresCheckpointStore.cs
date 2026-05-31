using System;
using Npgsql;
using Shared.Contracts;

namespace Sync.Persistence
{
    public sealed class PostgresCheckpointStore : ISyncCheckpointStore
    {
        private readonly string _connectionString;
        private readonly string _sourceName;

        public PostgresCheckpointStore(string connectionString, string sourceName = "legacy-orders")
        {
            _connectionString = PostgresConnection.RequireConnectionString(connectionString);
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                throw new ArgumentException("Source name is required.", nameof(sourceName));
            }

            _sourceName = sourceName;
        }

        public DateTime GetLastUpdatedAtUtc()
        {
            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(
                "select last_updated_at_utc from sync_checkpoints where source_name = @source_name limit 1",
                connection))
            {
                command.Parameters.AddWithValue("source_name", _sourceName);
                var value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                {
                    return DateTime.UtcNow.AddYears(-1);
                }

                return DateTime.SpecifyKind((DateTime)value, DateTimeKind.Utc);
            }
        }

        public void SaveLastUpdatedAtUtc(DateTime value)
        {
            var utc = value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();

            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(@"
insert into sync_checkpoints (source_name, last_updated_at_utc, updated_at_utc)
values (@source_name, @last_updated_at_utc, @updated_at_utc)
on conflict (source_name) do update set
    last_updated_at_utc = excluded.last_updated_at_utc,
    updated_at_utc = excluded.updated_at_utc",
                connection))
            {
                command.Parameters.AddWithValue("source_name", _sourceName);
                command.Parameters.AddWithValue("last_updated_at_utc", utc);
                command.Parameters.AddWithValue("updated_at_utc", DateTime.UtcNow);
                command.ExecuteNonQuery();
            }

            ComponentDemoLog.Step("5", "sync_checkpoints сохранён: last_updated_at_utc = " + utc.ToString("O"));
        }
    }
}
