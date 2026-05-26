using System;
using System.Collections.Generic;

namespace Sync.Transform
{
    /// <summary>Таблица соответствия статусов legacy → modern (глава 3.3).</summary>
    public static class LegacyStatusMapper
    {
        private static readonly IReadOnlyDictionary<int, string> Map = new Dictionary<int, string>
        {
            { 0, "New" },
            { 1, "Processing" },
            { 2, "Completed" },
            { 3, "Cancelled" }
        };

        public static string ToModernStatus(int statusCode)
        {
            if (!Map.TryGetValue(statusCode, out var status))
            {
                throw new InvalidOperationException("Unknown legacy status code: " + statusCode);
            }

            return status;
        }

        public static bool IsKnownStatusCode(int statusCode)
        {
            return Map.ContainsKey(statusCode);
        }
    }
}
