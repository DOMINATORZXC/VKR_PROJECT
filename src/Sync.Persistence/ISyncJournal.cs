namespace Sync.Persistence
{
    /// <summary>Компонент 4 + 5: журнал операций и учёт ошибок (реализация в БД — следующий этап).</summary>
    public interface ISyncJournal
    {
        long BeginJob(string sourceName);
        void CompleteJob(long jobId, string message);
        void FailJob(long jobId, string message);
        void RecordSuccess(string sourceName, string entityType, string entityId, string details);
        void RecordError(string sourceName, string entityType, string entityId, string errorText);
    }
}
