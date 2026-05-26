using Shared.Contracts;
using System;

namespace Sync.Transform
{
    /// <summary>Проверка корректности данных перед преобразованием (глава 3.3).</summary>
    public static class LegacyOrderValidator
    {
        public static bool TryValidate(LegacyOrder order, out string errorMessage)
        {
            errorMessage = null;

            if (order == null)
            {
                errorMessage = "Order is null.";
                return false;
            }

            if (order.Id <= 0)
            {
                errorMessage = "Order id must be positive.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(order.CustomerName))
            {
                errorMessage = "Customer name is required.";
                return false;
            }

            if (order.Amount < 0)
            {
                errorMessage = "Amount cannot be negative.";
                return false;
            }

            if (!LegacyStatusMapper.IsKnownStatusCode(order.StatusCode))
            {
                errorMessage = "Unknown status code: " + order.StatusCode;
                return false;
            }

            return true;
        }

        public static void Validate(LegacyOrder order)
        {
            if (!TryValidate(order, out var error))
            {
                throw new InvalidOperationException(error);
            }
        }
    }
}
