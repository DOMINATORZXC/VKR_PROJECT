using System;
using Npgsql;
using Shared.Contracts;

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
                ComponentDemoLog.Banner("4", "Журналирование (Sync.Persistence → PostgreSQL)");
                ComponentDemoLog.Step("4", "sync_jobs: запуск job #" + jobId + ", source=" + sourceName);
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

        public void RecordPending(long jobId, string sourceName, string entityType, string entityId, string details = null)
        {
            UpsertEntityLog(jobId, sourceName, entityType, entityId, SyncEntityStatus.Pending, details);
            WriteJournalDemo("pending", sourceName, entityType, entityId, details);
        }

        public void RecordSuccess(long jobId, string sourceName, string entityType, string entityId, string details)
        {
            UpsertEntityLog(jobId, sourceName, entityType, entityId, SyncEntityStatus.Synced, details);
            WriteJournalDemo("synced", sourceName, entityType, entityId, details);
        }

        public void RecordError(long jobId, string sourceName, string entityType, string entityId, string errorText)
        {
            UpsertEntityLog(jobId, sourceName, entityType, entityId, SyncEntityStatus.Failed, errorText);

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

            WriteJournalDemo("failed", sourceName, entityType, entityId, errorText);
        }

        private void UpsertEntityLog(
            long jobId,
            string sourceName,
            string entityType,
            string entityId,
            string syncStatus,
            string details)
        {
            var now = DateTime.UtcNow;

            using (var connection = PostgresConnection.Open(_connectionString))
            using (var command = new NpgsqlCommand(@"
insert into sync_entity_log (
    job_id, source_name, entity_type, entity_id, sync_status, details, created_at_utc, updated_at_utc)
values (
    @job_id, @source_name, @entity_type, @entity_id, @sync_status, @details, @now, @now)
on conflict (source_name, entity_type, entity_id)
do update set
    job_id = excluded.job_id,
    sync_status = excluded.sync_status,
    details = excluded.details,
    updated_at_utc = excluded.updated_at_utc",
                connection))
            {
                command.Parameters.AddWithValue("job_id", jobId);
                command.Parameters.AddWithValue("source_name", sourceName);
                command.Parameters.AddWithValue("entity_type", entityType);
                command.Parameters.AddWithValue("entity_id", entityId);
                command.Parameters.AddWithValue("sync_status", syncStatus);
                command.Parameters.AddWithValue("details", (object)details ?? DBNull.Value);
                command.Parameters.AddWithValue("now", now);
                command.ExecuteNonQuery();
            }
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

        private static void WriteJournalDemo(string syncStatus, string sourceName, string entityType, string entityId, string details)
        {
            ComponentDemoLog.Step("4", "sync_entity_log ← " + syncStatus.ToUpperInvariant()
                + " | " + sourceName + "/" + entityType + "/" + entityId
                + (string.IsNullOrWhiteSpace(details) ? string.Empty : " | " + details));
        }
    }
}
