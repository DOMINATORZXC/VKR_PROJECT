using System;

namespace Sync.Persistence
{
    /// <summary>Консольная реализация журнала без БД (fallback, если не задан PostgresConnectionString).</summary>
    public sealed class ConsoleSyncJournal : ISyncJournal
    {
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

        public void RecordSuccess(string sourceName, string entityType, string entityId, string details)
        {
            Console.WriteLine("[JOURNAL] OK " + sourceName + "/" + entityType + "/" + entityId + " — " + details);
        }

        public void RecordError(string sourceName, string entityType, string entityId, string errorText)
        {
            Console.WriteLine("[JOURNAL] ERROR " + sourceName + "/" + entityType + "/" + entityId + " — " + errorText);
        }
    }
}
