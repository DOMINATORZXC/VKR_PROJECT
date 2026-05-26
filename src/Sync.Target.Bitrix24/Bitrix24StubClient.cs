using Shared.Contracts;
using System;
using System.Text.Json;

namespace Sync.Target.Bitrix24
{
    /// <summary>Устаревшая заглушка Bitrix24; для ВКР используйте <see cref="ModernRestClient"/>.</summary>
    public sealed class Bitrix24StubClient : ITargetSystemClient
    {
        private readonly string _webhookUrl;

        public Bitrix24StubClient(string webhookUrl)
        {
            if (string.IsNullOrWhiteSpace(webhookUrl))
            {
                throw new ArgumentException("Bitrix webhook URL is required.", nameof(webhookUrl));
            }

            _webhookUrl = webhookUrl;
        }

        public SyncOperationResult Upsert(SyncOrderMessage message)
        {
            try
            {
                var payload = new
                {
                    fields = new
                    {
                        TITLE = "Order " + message.OrderId,
                        OPPORTUNITY = message.TotalAmount,
                        COMMENTS = "Customer=" + message.CustomerName + "; Status=" + message.Status
                    }
                };

                Console.WriteLine("[BITRIX_STUB] POST " + _webhookUrl + "crm.deal.add");
                Console.WriteLine("[BITRIX_STUB] Payload: " + JsonSerializer.Serialize(payload));

                return new SyncOperationResult
                {
                    Outcome = SyncOutcome.Created,
                    TargetEntityId = "stub-deal-" + message.OrderId,
                    Message = "Stub: deal would be created or updated."
                };
            }
            catch (Exception ex)
            {
                return new SyncOperationResult
                {
                    Outcome = SyncOutcome.TransientError,
                    Message = ex.Message
                };
            }
        }
    }
}
