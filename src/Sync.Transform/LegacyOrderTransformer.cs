using Shared.Contracts;
using System;

namespace Sync.Transform
{
    public sealed class LegacyOrderTransformer : IOrderTransformer
    {
        public SyncOrderMessage ToSyncMessage(LegacyOrder order)
        {
            LegacyOrderValidator.Validate(order);

            var status = LegacyStatusMapper.ToModernStatus(order.StatusCode);
            var message = new SyncOrderMessage
            {
                OrderId = order.Id,
                CustomerName = order.CustomerName.Trim(),
                TotalAmount = order.Amount,
                Status = status,
                SourceUpdatedAtUtc = order.CreatedDateUtc == default
                    ? ParseCreatedDate(order.CreatedDate)
                    : order.CreatedDateUtc
            };

            ComponentDemoLog.Banner("2", "Преобразование данных (Sync.Transform)");
            ComponentDemoLog.Step("2", "LegacyOrder → SyncOrderMessage (JSON для API)");
            ComponentDemoLog.Data("2", "orderId", message.OrderId.ToString());
            ComponentDemoLog.Data("2", "customerName", message.CustomerName);
            ComponentDemoLog.Data("2", "totalAmount", message.TotalAmount.ToString("0.00"));
            ComponentDemoLog.Data("2", "status", message.Status + " (из кода 1С: " + order.StatusCode + ")");
            Console.WriteLine();

            return message;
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
