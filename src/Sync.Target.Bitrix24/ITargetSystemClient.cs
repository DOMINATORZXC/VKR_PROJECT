using Shared.Contracts;

namespace Sync.Target.Bitrix24
{
    /// <summary>Компонент 3: взаимодействие с API целевой (современной) системы.</summary>
    public interface ITargetSystemClient
    {
        SyncOperationResult Upsert(SyncOrderMessage message);
    }
}
