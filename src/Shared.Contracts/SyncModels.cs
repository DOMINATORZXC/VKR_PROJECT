using System;
using System.Text.Json.Serialization;

namespace Shared.Contracts
{
    /// <summary>Сообщение для современной системы после преобразования (глава 3.3).</summary>
    public class SyncOrderMessage
    {
        [JsonPropertyName("orderId")]
        public int OrderId { get; set; }

        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; }

        [JsonPropertyName("totalAmount")]
        public decimal TotalAmount { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonIgnore]
        public DateTime SourceUpdatedAtUtc { get; set; }
    }

    public enum SyncOutcome
    {
        Success,
        Created,
        Updated,
        Duplicate,
        TransientError,
        PermanentError
    }

    public class SyncOperationResult
    {
        public SyncOutcome Outcome { get; set; }
        public string TargetEntityId { get; set; }
        public string Message { get; set; }

        public bool IsSuccess =>
            Outcome == SyncOutcome.Success
            || Outcome == SyncOutcome.Created
            || Outcome == SyncOutcome.Updated
            || Outcome == SyncOutcome.Duplicate;
    }
}
