namespace Sync.Persistence
{
    /// <summary>Компонент 5: учёт соответствий legacy ↔ целевая система.</summary>
    public interface IIdMappingStore
    {
        bool TryGetTargetId(string sourceName, string sourceEntityId, out string targetEntityId);
        void SaveMapping(string sourceName, string sourceEntityId, string targetName, string targetEntityId);
    }
}
