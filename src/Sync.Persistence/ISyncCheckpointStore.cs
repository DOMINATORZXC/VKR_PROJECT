using System;

namespace Sync.Persistence
{
    /// <summary>Компонент 5 (часть): хранение watermark синхронизации.</summary>
    public interface ISyncCheckpointStore
    {
        DateTime GetLastUpdatedAtUtc();
        void SaveLastUpdatedAtUtc(DateTime value);
    }
}
