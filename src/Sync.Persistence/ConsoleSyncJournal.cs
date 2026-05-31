using System;
using System.Collections.Generic;

namespace Sync.Persistence
{
    /// <summary>Консольная реализация журнала без БД (fallback, если не задан PostgresConnectionString).</summary>
    public sealed class ConsoleSyncJournal : ISyncJournal
    {
        private readonly Dictionary<string, string> _entityStatuses = new Dictionary<string, string>(StringComparer.Ordinal);
        private long _nextJobId = 1;

        public long BeginJob(string sourceName)
        {
            var jobId = _nextJobId++;
            Console.WriteLine("[JOB] #" + jobId + " started for source: " + sourceName);
            return jobId;
        }

        public void CompleteJob(long jobId, string message)
        {
            Console.WriteLine("[JOB] #" + jobId + " completed. " + message);
        }

        public void FailJob(long jobId, string message)
        {
            Console.WriteLine("[JOB] #" + jobId + " failed. " + message);
        }

        public void RecordPending(long jobId, string sourceName, string entityType, string entityId, string details = null)
        {
            SetStatus(sourceName, entityType, entityId, SyncEntityStatus.Pending);
            WriteEntry("PENDING", jobId, sourceName, entityType, entityId, details);
        }

        public void RecordSuccess(long jobId, string sourceName, string entityType, string entityId, string details)
        {
            SetStatus(sourceName, entityType, entityId, SyncEntityStatus.Synced);
            WriteEntry("OK", jobId, sourceName, entityType, entityId, details);
        }

        public void RecordError(long jobId, string sourceName, string entityType, string entityId, string errorText)
        {
            SetStatus(sourceName, entityType, entityId, SyncEntityStatus.Failed);
            WriteEntry("ERROR", jobId, sourceName, entityType, entityId, errorText);
        }

        private void SetStatus(string sourceName, string entityType, string entityId, string status)
        {
            _entityStatuses[sourceName + "/" + entityType + "/" + entityId] = status;
        }

        private static void WriteEntry(string label, long jobId, string sourceName, string entityType, string entityId, string details)
        {
            Console.WriteLine("[JOURNAL] " + label + " job=" + jobId + " " + sourceName + "/" + entityType + "/" + entityId
                + (string.IsNullOrWhiteSpace(details) ? string.Empty : " — " + details));
        }
    }
}
