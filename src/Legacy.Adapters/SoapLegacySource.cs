using Legacy.Adapters.Soap;
using Shared.Contracts;
using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

namespace Legacy.Adapters
{
    /// <summary>
    /// Компонент 1: извлечение заказов из legacy SOAP/XML веб-сервиса (имитация 1С:Предприятие 8).
    /// </summary>
    public sealed class SoapLegacySource : ILegacySource
    {
        private readonly string _serviceUrl;
        private readonly string _soapAction;

        public SoapLegacySource(string serviceUrl, string soapAction = null)
        {
            if (string.IsNullOrWhiteSpace(serviceUrl))
            {
                throw new ArgumentException("SOAP service URL is required.", nameof(serviceUrl));
            }

            _serviceUrl = serviceUrl.TrimEnd('/');
            _soapAction = string.IsNullOrWhiteSpace(soapAction)
                ? SoapNamespaces.GetChangedOrdersAction
                : soapAction;
        }

        public IReadOnlyList<LegacyOrder> GetChangedOrders(DateTime sinceUtc)
        {
            ComponentDemoLog.Banner(
                "1",
                "Legacy-система (имитация 1С, SOAP/XML)",
                "Операция GetChangedOrders, sinceUtc=" + sinceUtc.ToString("O"));

            var requestXml = SoapEnvelopeBuilder.BuildGetChangedOrdersRequest(sinceUtc);
            ComponentDemoLog.Step("1", "SOAP POST → " + _serviceUrl);
            ComponentDemoLog.Data("1", "SOAPAction", _soapAction);
            ComponentDemoLog.Step("1", "Тело запроса (XML)");
            Console.WriteLine(requestXml);
            Console.WriteLine();

            var responseXml = PostSoap(requestXml);
            var orders = SoapOrderResponseParser.Parse(responseXml);

            ComponentDemoLog.Step("1", "Ответ разобран: заказов — " + orders.Count);
            foreach (var order in orders.Take(5))
            {
                ComponentDemoLog.Data("1", "Заказ Ref=" + order.Id, order.CustomerName + ", сумма=" + order.Amount + ", статус=" + order.StatusCode);
            }

            if (orders.Count > 5)
            {
                ComponentDemoLog.Step("1", "... и ещё " + (orders.Count - 5) + " заказ(ов)");
            }

            Console.WriteLine();
            return orders;
        }

        private string PostSoap(string requestXml)
        {
            var request = WebRequest.CreateHttp(_serviceUrl);
            request.Method = "POST";
            request.ContentType = "text/xml; charset=utf-8";
            request.Headers.Add("SOAPAction", "\"" + _soapAction + "\"");

            var payload = Encoding.UTF8.GetBytes(requestXml);
            request.ContentLength = payload.Length;

            using (var stream = request.GetRequestStream())
            {
                stream.Write(payload, 0, payload.Length);
            }

            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (WebException ex) when (ex.Response != null)
            {
                using (var reader = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                {
                    var faultBody = reader.ReadToEnd();
                    throw new InvalidOperationException(
                        "Legacy SOAP call failed: " + ex.Message + Environment.NewLine + faultBody,
                        ex);
                }
            }
        }
    }
}
