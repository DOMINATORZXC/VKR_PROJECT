namespace Sync.Persistence
{
    /// <summary>Статус синхронизации записи в журнале операций.</summary>
    public static class SyncEntityStatus
    {
        public const string Pending = "pending";
        public const string Synced = "synced";
        public const string Failed = "failed";
    }
}
