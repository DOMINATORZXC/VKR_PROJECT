using System;
using System.Text.Json.Serialization;

namespace Shared.Contracts
{
    /// <summary>Заказ legacy-системы (глава 3.2–3.3).</summary>
    public class LegacyOrder
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; }

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("statusCode")]
        public int StatusCode { get; set; }

        [JsonPropertyName("createdDate")]
        public string CreatedDate { get; set; }

        [JsonIgnore]
        public DateTime CreatedDateUtc { get; set; }
    }

    public class SyncCheckpoint
    {
        public DateTime LastUpdatedAtUtc { get; set; }
    }
}
