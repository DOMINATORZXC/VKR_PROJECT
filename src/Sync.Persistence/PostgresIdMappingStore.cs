using System;
using Npgsql;

namespace Sync.Persistence
{
    public sealed class PostgresIdMappingStore : IIdMappingStore
    {
        private readonly string _connectionString;

        public PostgresIdMappingStore(string connectionString)
        {
            _connectionString = PostgresConnection.RequireConnectionString(connectionString);
        }

        public bool TryGetTargetId(string sourceName, string sourceEntityId, out string targetEntityId)
        {
            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(@"
select target_entity_id
from id_mappings
where source_name = @source_name and source_entity_id = @source_entity_id
order by id desc
limit 1",
                connection))
            {
                command.Parameters.AddWithValue("source_name", sourceName);
                command.Parameters.AddWithValue("source_entity_id", sourceEntityId);
                var value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                {
                    targetEntityId = null;
                    return false;
                }

                targetEntityId = (string)value;
                return true;
            }
        }

        public void SaveMapping(string sourceName, string sourceEntityId, string targetName, string targetEntityId)
        {
            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(@"
insert into id_mappings (source_name, source_entity_id, target_name, target_entity_id, created_at_utc)
values (@source_name, @source_entity_id, @target_name, @target_entity_id, @created_at_utc)
on conflict (source_name, source_entity_id, target_name) do update set
    target_entity_id = excluded.target_entity_id,
    created_at_utc = excluded.created_at_utc",
                connection))
            {
                command.Parameters.AddWithValue("source_name", sourceName);
                command.Parameters.AddWithValue("source_entity_id", sourceEntityId);
                command.Parameters.AddWithValue("target_name", targetName);
                command.Parameters.AddWithValue("target_entity_id", targetEntityId);
                command.Parameters.AddWithValue("created_at_utc", DateTime.UtcNow);
                command.ExecuteNonQuery();
            }
        }
    }
}
