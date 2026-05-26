using Shared.Contracts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.Json;

namespace Legacy.Adapters
{
    public sealed class HttpLegacySource : ILegacySource
    {
        private readonly string _baseUrl;

        public HttpLegacySource(string baseUrl)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new ArgumentException("Legacy base URL is required.", nameof(baseUrl));
            }

            _baseUrl = baseUrl.TrimEnd('/');
        }

        public IReadOnlyList<LegacyOrder> GetChangedOrders(DateTime sinceUtc)
        {
            var requestUrl = _baseUrl + "/orders/changes?sinceUtc=" + Uri.EscapeDataString(sinceUtc.ToString("O"));
            var request = WebRequest.CreateHttp(requestUrl);
            request.Method = "GET";

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var reader = new StreamReader(stream))
            {
                var json = reader.ReadToEnd();
                var orders = JsonSerializer.Deserialize<List<LegacyOrder>>(json) ?? new List<LegacyOrder>();
                foreach (var order in orders)
                {
                    if (order.CreatedDateUtc == default && !string.IsNullOrWhiteSpace(order.CreatedDate))
                    {
                        if (DateTime.TryParse(order.CreatedDate, out var parsed))
                        {
                            order.CreatedDateUtc = parsed.ToUniversalTime();
                        }
                    }
                }

                return orders;
            }
        }
    }
}
