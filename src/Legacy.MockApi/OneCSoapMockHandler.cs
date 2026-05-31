using Shared.Contracts;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;

namespace Legacy.MockApi
{
    /// <summary>Имитация SOAP веб-сервиса 1С:Предприятие 8 (заказы клиентов, XML).</summary>
    internal static class OneCSoapMockHandler
    {
        private const string SoapNs = "http://schemas.xmlsoap.org/soap/envelope/";
        private const string OneCWs = "http://v8.1c.ru/8.2/managed-application/ws";

        private static readonly List<MockOrder> Orders = new List<MockOrder>
        {
            new MockOrder(125, "Иванов Иван Иванович", 15000m, 2, DateTime.UtcNow.AddMinutes(-30)),
            new MockOrder(126, "Петрова Анна Сергеевна", 8200m, 1, DateTime.UtcNow.AddMinutes(-12))
        };

        public static bool TryHandle(HttpListenerRequest request, HttpListenerResponse response)
        {
            if (!string.Equals(request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var path = request.Url.AbsolutePath;
            if (!path.EndsWith("/ws/orders.1cws", StringComparison.OrdinalIgnoreCase)
                && !path.EndsWith("/soap/orders", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string requestBody;
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
            {
                requestBody = reader.ReadToEnd();
            }

            if (requestBody.IndexOf("GetChangedOrders", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var sinceUtc = ParseSinceUtc(requestBody);
                var changed = Orders.Where(o => o.CreatedDateUtc > sinceUtc).OrderBy(o => o.CreatedDateUtc).ToList();

                ComponentDemoLog.Banner("1", "Legacy-сервер (mock 1С) — приём SOAP-запроса");
                ComponentDemoLog.Step("1", "Операция GetChangedOrders, заказов к выдаче: " + changed.Count);
                ComponentDemoLog.Step("1", "Формирование SOAP/XML ответа (DocumentObject.ЗаказКлиента)");
                Console.WriteLine();

                WriteSoap(response, BuildGetChangedOrdersResponse(changed));
                return true;
            }

            if (requestBody.IndexOf("SimulateOrderUpdate", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var first = Orders[0];
                first.StatusCode = first.StatusCode == 0 ? 1 : 0;
                first.CreatedDateUtc = DateTime.UtcNow;
                WriteSoap(response, BuildSimulateUpdateResponse(first));
                return true;
            }

            WriteSoapFault(response, "Unknown SOAP operation.");
            return true;
        }

        public static void SimulateFirstOrderUpdate()
        {
            var first = Orders[0];
            first.StatusCode = first.StatusCode == 0 ? 1 : 0;
            first.CreatedDateUtc = DateTime.UtcNow;
        }

        private static DateTime ParseSinceUtc(string requestBody)
        {
            try
            {
                var document = new XmlDocument { XmlResolver = null };
                document.LoadXml(requestBody);
                var nodes = document.GetElementsByTagName("*");
                for (var i = 0; i < nodes.Count; i++)
                {
                    var node = nodes[i];
                    if (string.Equals(node.LocalName, "SinceUtc", StringComparison.Ordinal)
                        && !string.IsNullOrWhiteSpace(node.InnerText)
                        && DateTime.TryParse(node.InnerText, out var parsed))
                    {
                        return parsed.ToUniversalTime();
                    }
                }
            }
            catch
            {
                // ignore parse errors, return wide window
            }

            return DateTime.UtcNow.AddYears(-1);
        }

        private static string BuildGetChangedOrdersResponse(IReadOnlyList<MockOrder> orders)
        {
            var settings = new XmlWriterSettings { Encoding = Encoding.UTF8, OmitXmlDeclaration = false, Indent = true };
            using (var buffer = new MemoryStream())
            using (var writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("soap", "Envelope", SoapNs);
                writer.WriteAttributeString("xmlns", "m", null, OneCWs);
                writer.WriteStartElement("soap", "Body", SoapNs);
                writer.WriteStartElement("GetChangedOrdersResponse", OneCWs);
                writer.WriteStartElement("Return", OneCWs);

                for (var i = 0; i < orders.Count; i++)
                {
                    WriteOrder(writer, orders[i]);
                }

                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndDocument();
                writer.Flush();
                return Encoding.UTF8.GetString(buffer.ToArray());
            }
        }

        private static string BuildSimulateUpdateResponse(MockOrder order)
        {
            var settings = new XmlWriterSettings { Encoding = Encoding.UTF8, OmitXmlDeclaration = false, Indent = true };
            using (var buffer = new MemoryStream())
            using (var writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("soap", "Envelope", SoapNs);
                writer.WriteAttributeString("xmlns", "m", null, OneCWs);
                writer.WriteStartElement("soap", "Body", SoapNs);
                writer.WriteStartElement("SimulateOrderUpdateResponse", OneCWs);
                writer.WriteElementString("Ref", OneCWs, order.Id.ToString(CultureInfo.InvariantCulture));
                writer.WriteElementString("Статус", OneCWs, order.StatusCode.ToString(CultureInfo.InvariantCulture));
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndDocument();
                writer.Flush();
                return Encoding.UTF8.GetString(buffer.ToArray());
            }
        }

        private static void WriteOrder(XmlWriter writer, MockOrder order)
        {
            writer.WriteStartElement("DocumentObject.ЗаказКлиента", OneCWs);
            writer.WriteElementString("Ref", OneCWs, order.Id.ToString(CultureInfo.InvariantCulture));
            writer.WriteElementString("Контрагент", OneCWs, order.CustomerName);
            writer.WriteElementString("СуммаДокумента", OneCWs, order.Amount.ToString("0.00", CultureInfo.InvariantCulture));
            writer.WriteElementString("Статус", OneCWs, order.StatusCode.ToString(CultureInfo.InvariantCulture));
            writer.WriteElementString("Дата", OneCWs, order.CreatedDateUtc.ToString("O", CultureInfo.InvariantCulture));
            writer.WriteEndElement();
        }

        private static void WriteSoap(HttpListenerResponse response, string soapXml)
        {
            response.StatusCode = (int)HttpStatusCode.OK;
            response.ContentType = "text/xml; charset=utf-8";
            var buffer = Encoding.UTF8.GetBytes(soapXml);
            response.ContentLength64 = buffer.Length;
            using (var stream = response.OutputStream)
            {
                stream.Write(buffer, 0, buffer.Length);
            }
        }

        private static void WriteSoapFault(HttpListenerResponse response, string message)
        {
            var fault = @"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <soap:Fault>
      <faultcode>soap:Client</faultcode>
      <faultstring>" + XmlEscape(message) + @"</faultstring>
    </soap:Fault>
  </soap:Body>
</soap:Envelope>";
            WriteSoap(response, fault);
        }

        private static string XmlEscape(string value)
        {
            return string.IsNullOrEmpty(value)
                ? string.Empty
                : value
                    .Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;");
        }

        private sealed class MockOrder
        {
            public MockOrder(int id, string customerName, decimal amount, int statusCode, DateTime createdDateUtc)
            {
                Id = id;
                CustomerName = customerName;
                Amount = amount;
                StatusCode = statusCode;
                CreatedDateUtc = createdDateUtc;
            }

            public int Id { get; }
            public string CustomerName { get; }
            public decimal Amount { get; }
            public int StatusCode { get; set; }
            public DateTime CreatedDateUtc { get; set; }
        }
    }
}
