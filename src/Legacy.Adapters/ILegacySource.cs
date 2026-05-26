using Shared.Contracts;
using System;
using System.Collections.Generic;

namespace Legacy.Adapters
{
    /// <summary>Компонент 1: извлечение данных из legacy-источника.</summary>
    public interface ILegacySource
    {
        IReadOnlyList<LegacyOrder> GetChangedOrders(DateTime sinceUtc);
    }
}
