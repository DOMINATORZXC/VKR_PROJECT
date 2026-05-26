using Shared.Contracts;
using System;

namespace Sync.Transform
{
    public sealed class LegacyOrderTransformer : IOrderTransformer
    {
        public SyncOrderMessage ToSyncMessage(LegacyOrder order)
        {
            LegacyOrderValidator.Validate(order);

            return new SyncOrderMessage
            {
                OrderId = order.Id,
                CustomerName = order.CustomerName.Trim(),
                TotalAmount = order.Amount,
                Status = LegacyStatusMapper.ToModernStatus(order.StatusCode),
                SourceUpdatedAtUtc = order.CreatedDateUtc == default
                    ? ParseCreatedDate(order.CreatedDate)
                    : order.CreatedDateUtc
            };
        }

        private static DateTime ParseCreatedDate(string createdDate)
        {
            if (DateTime.TryParse(createdDate, out var parsed))
            {
                return parsed.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
                    : parsed.ToUniversalTime();
            }

            return DateTime.UtcNow;
        }
    }
}
