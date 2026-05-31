using Shared.Contracts;
using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Modern.MockApi
{
    /// <summary>Имитация REST API Битрикс24 CRM (приём JSON заказов).</summary>
    internal static class Program
    {
        private static void Main()
        {
            var listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:5020/");
            listener.Start();

            ComponentDemoLog.Banner(
                "3",
                "Современная система (имитация Битрикс24 CRM)",
                "REST API: POST /api/orders — приём JSON после преобразования");

            Console.WriteLine("Адрес: http://localhost:5020/api/orders");
            Console.WriteLine("Ожидание запросов от Sync.Service (Компонент 3)...");
            Console.WriteLine("Нажмите Ctrl+C для остановки.");
            Console.WriteLine();

            while (true)
            {
                var context = listener.GetContext();
                try
                {
                    HandleRequest(context);
                }
                catch (Exception ex)
                {
                    WriteJson(context.Response, HttpStatusCode.InternalServerError, new { error = ex.Message });
                }
                finally
                {
                    context.Response.Close();
                }
            }
        }

        private static void HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            var path = request.Url.AbsolutePath.TrimEnd('/').ToLowerInvariant();

            if (request.HttpMethod == "GET" && path == "/health")
            {
                WriteJson(response, HttpStatusCode.OK, new { status = "ok", service = "modern-bitrix24-mock" });
                return;
            }

            if (request.HttpMethod == "POST" && path == "/api/orders")
            {
                string body;
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
                {
                    body = reader.ReadToEnd();
                }

                var message = JsonSerializer.Deserialize<SyncOrderMessage>(body);
                if (message == null)
                {
                    WriteJson(response, HttpStatusCode.BadRequest, new { error = "invalid_json" });
                    return;
                }

                var dealId = "B24-DEAL-" + message.OrderId;

                ComponentDemoLog.Banner("3", "Современная система (имитация Битрикс24 CRM)");
                ComponentDemoLog.Step("3", "Получен HTTP POST /api/orders");
                ComponentDemoLog.Data("3", "JSON (тело запроса)", body);
                ComponentDemoLog.Step("3", "Маппинг в поля сделки CRM (логическая модель B24)");
                ComponentDemoLog.Data("3", "TITLE", "Заказ №" + message.OrderId + " — " + message.CustomerName);
                ComponentDemoLog.Data("3", "OPPORTUNITY", message.TotalAmount.ToString("0.00"));
                ComponentDemoLog.Data("3", "COMMENTS", "Статус: " + message.Status);
                ComponentDemoLog.Data("3", "ID сделки (ответ)", dealId);
                Console.WriteLine();

                WriteJson(response, HttpStatusCode.OK, new
                {
                    result = dealId,
                    outcome = "created",
                    message = "Deal accepted by modern API mock"
                });
                return;
            }

            WriteJson(response, HttpStatusCode.NotFound, new { error = "endpoint_not_found", path });
        }

        private static void WriteJson(HttpListenerResponse response, HttpStatusCode status, object payload)
        {
            response.StatusCode = (int)status;
            response.ContentType = "application/json; charset=utf-8";
            var json = JsonSerializer.Serialize(payload);
            var buffer = Encoding.UTF8.GetBytes(json);
            response.ContentLength64 = buffer.Length;
            using (var stream = response.OutputStream)
            {
                stream.Write(buffer, 0, buffer.Length);
            }
        }
    }
}
