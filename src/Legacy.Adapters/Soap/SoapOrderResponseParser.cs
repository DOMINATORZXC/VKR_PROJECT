using Shared.Contracts;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace Legacy.Adapters.Soap
{
    /// <summary>
    /// Разбор SOAP-ответа 1С: элементы DocumentObject.ЗаказКлиента → <see cref="LegacyOrder"/>.
    /// </summary>
    internal static class SoapOrderResponseParser
    {
        private static readonly string[] OrderContainerNames =
        {
            "DocumentObject.ЗаказКлиента",
            "ЗаказКлиента",
            "Order"
        };

        public static IReadOnlyList<LegacyOrder> Parse(string soapXml)
        {
            if (string.IsNullOrWhiteSpace(soapXml))
            {
                throw new InvalidOperationException("SOAP response is empty.");
            }

            var document = new XmlDocument { XmlResolver = null };
            document.LoadXml(soapXml);

            var orders = new List<LegacyOrder>();
            var orderNodes = FindOrderNodes(document);

            foreach (XmlNode orderNode in orderNodes)
            {
                var order = MapOrderNode(orderNode);
                if (order != null)
                {
                    orders.Add(order);
                }
            }

            return orders;
        }

        private static List<XmlNode> FindOrderNodes(XmlDocument document)
        {
            var result = new List<XmlNode>();
            var all = document.GetElementsByTagName("*");

            for (var i = 0; i < all.Count; i++)
            {
                var node = all[i];
                if (IsOrderContainer(node))
                {
                    result.Add(node);
                }
            }

            return result;
        }

        private static bool IsOrderContainer(XmlNode node)
        {
            var localName = node.LocalName;
            for (var i = 0; i < OrderContainerNames.Length; i++)
            {
                if (string.Equals(localName, OrderContainerNames[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static LegacyOrder MapOrderNode(XmlNode orderNode)
        {
            var idText = GetChildText(orderNode, "Ref", "Ссылка", "Id", "Номер");
            if (!int.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) || id <= 0)
            {
                return null;
            }

            var customerName = GetChildText(orderNode, "Контрагент", "CustomerName", "Покупатель");
            var amountText = GetChildText(orderNode, "СуммаДокумента", "Amount", "Сумма");
            var statusText = GetChildText(orderNode, "Статус", "StatusCode", "СтатусЗаказа");
            var createdDate = GetChildText(orderNode, "Дата", "CreatedDate", "Date");

            if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            {
                amount = 0m;
            }

            if (!int.TryParse(statusText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var statusCode))
            {
                statusCode = 0;
            }

            var createdUtc = ParseCreatedDateUtc(createdDate);

            return new LegacyOrder
            {
                Id = id,
                CustomerName = customerName,
                Amount = amount,
                StatusCode = statusCode,
                CreatedDate = createdDate,
                CreatedDateUtc = createdUtc
            };
        }

        private static string GetChildText(XmlNode parent, params string[] localNames)
        {
            if (parent?.ChildNodes == null)
            {
                return null;
            }

            for (var i = 0; i < parent.ChildNodes.Count; i++)
            {
                var child = parent.ChildNodes[i];
                if (child.NodeType != XmlNodeType.Element)
                {
                    continue;
                }

                for (var j = 0; j < localNames.Length; j++)
                {
                    if (string.Equals(child.LocalName, localNames[j], StringComparison.Ordinal))
                    {
                        return child.InnerText?.Trim();
                    }
                }
            }

            return null;
        }

        private static DateTime ParseCreatedDateUtc(string createdDate)
        {
            if (string.IsNullOrWhiteSpace(createdDate))
            {
                return DateTime.UtcNow;
            }

            if (DateTime.TryParse(createdDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
                || DateTime.TryParse(createdDate, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.AssumeUniversal, out parsed))
            {
                return parsed.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
                    : parsed.ToUniversalTime();
            }

            return DateTime.UtcNow;
        }
    }
}
