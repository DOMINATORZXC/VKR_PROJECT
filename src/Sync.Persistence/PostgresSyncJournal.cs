using System;
using Npgsql;

namespace Sync.Persistence
{
    public sealed class PostgresSyncJournal : ISyncJournal
    {
        private readonly string _connectionString;

        public PostgresSyncJournal(string connectionString)
        {
            _connectionString = PostgresConnection.RequireConnectionString(connectionString);
        }

        public long BeginJob(string sourceName)
        {
            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(@"
insert into sync_jobs (started_at_utc, status, message)
values (@started_at_utc, @status, @message)
returning id",
                connection))
            {
                command.Parameters.AddWithValue("started_at_utc", DateTime.UtcNow);
                command.Parameters.AddWithValue("status", "running");
                command.Parameters.AddWithValue("message", "source=" + sourceName);
                var jobId = Convert.ToInt64(command.ExecuteScalar());
                Console.WriteLine("[JOB] #" + jobId + " started for source: " + sourceName);
                return jobId;
            }
        }

        public void CompleteJob(long jobId, string message)
        {
            FinishJob(jobId, "completed", message);
            Console.WriteLine("[JOB] #" + jobId + " completed. " + message);
        }

        public void FailJob(long jobId, string message)
        {
            FinishJob(jobId, "failed", message);
            Console.WriteLine("[JOB] #" + jobId + " failed. " + message);
        }

        public void RecordSuccess(string sourceName, string entityType, string entityId, string details)
        {
            Console.WriteLine("[JOURNAL] OK " + sourceName + "/" + entityType + "/" + entityId + " — " + details);
        }

        public void RecordError(string sourceName, string entityType, string entityId, string errorText)
        {
            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(@"
insert into sync_errors (source_name, entity_type, entity_id, error_text, created_at_utc)
values (@source_name, @entity_type, @entity_id, @error_text, @created_at_utc)",
                connection))
            {
                command.Parameters.AddWithValue("source_name", sourceName);
                command.Parameters.AddWithValue("entity_type", entityType);
                command.Parameters.AddWithValue("entity_id", entityId);
                command.Parameters.AddWithValue("error_text", errorText);
                command.Parameters.AddWithValue("created_at_utc", DateTime.UtcNow);
                command.ExecuteNonQuery();
            }

            Console.WriteLine("[JOURNAL] ERROR " + sourceName + "/" + entityType + "/" + entityId + " — " + errorText);
        }

        private void FinishJob(long jobId, string status, string message)
        {
            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(@"
update sync_jobs
set finished_at_utc = @finished_at_utc, status = @status, message = @message
where id = @id",
                connection))
            {
                command.Parameters.AddWithValue("id", jobId);
                command.Parameters.AddWithValue("finished_at_utc", DateTime.UtcNow);
                command.Parameters.AddWithValue("status", status);
                command.Parameters.AddWithValue("message", message ?? string.Empty);
                command.ExecuteNonQuery();
            }
        }
    }
}
