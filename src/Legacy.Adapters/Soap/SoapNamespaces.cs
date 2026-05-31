namespace Legacy.Adapters.Soap
{
    /// <summary>Константы SOAP/XML в стиле веб-сервиса 1С:Предприятие 8 (УТ/ERP).</summary>
    internal static class SoapNamespaces
    {
        public const string SoapEnvelope = "http://schemas.xmlsoap.org/soap/envelope/";
        public const string OneCWs = "http://v8.1c.ru/8.2/managed-application/ws";
        public const string GetChangedOrdersAction = "http://v8.1c.ru/8.2/managed-application/ws#OrdersExchange:GetChangedOrders";
    }
}
