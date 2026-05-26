using Shared.Contracts;

namespace Sync.Transform
{
    /// <summary>Компонент 2: преобразование legacy-модели во внутреннюю модель синхронизации.</summary>
    public interface IOrderTransformer
    {
        SyncOrderMessage ToSyncMessage(LegacyOrder order);
    }
}
