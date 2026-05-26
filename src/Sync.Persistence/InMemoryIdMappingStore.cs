using System.Collections.Generic;

namespace Sync.Persistence
{
    public sealed class InMemoryIdMappingStore : IIdMappingStore
    {
        private readonly Dictionary<string, string> _map = new Dictionary<string, string>();

        public bool TryGetTargetId(string sourceName, string sourceEntityId, out string targetEntityId)
        {
            var key = BuildKey(sourceName, sourceEntityId);
            return _map.TryGetValue(key, out targetEntityId);
        }

        public void SaveMapping(string sourceName, string sourceEntityId, string targetName, string targetEntityId)
        {
            _map[BuildKey(sourceName, sourceEntityId)] = targetName + ":" + targetEntityId;
        }

        private static string BuildKey(string sourceName, string sourceEntityId)
        {
            return sourceName + "|" + sourceEntityId;
        }
    }
}
