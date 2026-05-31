namespace Sync.Persistence
{
    /// <summary>
    /// Журнал операций синхронизации: запуски (sync_jobs), статус каждой записи (sync_entity_log), история ошибок (sync_errors).
    /// </summary>
    public interface ISyncJournal
    {
        long BeginJob(string sourceName);

        void CompleteJob(long jobId, string message);

        void FailJob(long jobId, string message);

        /// <summary>Запись ожидает передачи в целевую систему.</summary>
        void RecordPending(long jobId, string sourceName, string entityType, string entityId, string details = null);

        /// <summary>Запись успешно синхронизирована.</summary>
        void RecordSuccess(long jobId, string sourceName, string entityType, string entityId, string details);

        /// <summary>Обработка записи завершена с ошибкой.</summary>
        void RecordError(long jobId, string sourceName, string entityType, string entityId, string errorText);
    }
}
