using System;
using System.Globalization;
using System.Text;
using System.Xml;

namespace Legacy.Adapters.Soap
{
    /// <summary>Формирование SOAP 1.1 запроса GetChangedOrders к legacy веб-сервису.</summary>
    internal static class SoapEnvelopeBuilder
    {
        public static string BuildGetChangedOrdersRequest(DateTime sinceUtc)
        {
            var settings = new XmlWriterSettings
            {
                Encoding = Encoding.UTF8,
                OmitXmlDeclaration = false,
                Indent = false
            };

            using (var buffer = new System.IO.MemoryStream())
            using (var writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("soap", "Envelope", SoapNamespaces.SoapEnvelope);
                writer.WriteAttributeString("xmlns", "m", null, SoapNamespaces.OneCWs);
                writer.WriteStartElement("soap", "Body", SoapNamespaces.SoapEnvelope);
                writer.WriteStartElement("GetChangedOrders", SoapNamespaces.OneCWs);
                writer.WriteElementString("SinceUtc", SoapNamespaces.OneCWs, sinceUtc.ToString("O", CultureInfo.InvariantCulture));
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndDocument();
                writer.Flush();
                return Encoding.UTF8.GetString(buffer.ToArray());
            }
        }
    }
}
