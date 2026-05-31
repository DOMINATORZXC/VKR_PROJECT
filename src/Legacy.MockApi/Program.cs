using Shared.Contracts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Legacy.MockApi
{
    internal static class Program
    {
        private static readonly List<LegacyOrder> JsonOrders = new List<LegacyOrder>
        {
            new LegacyOrder
            {
                Id = 125,
                CustomerName = "Иванов Иван Иванович",
                Amount = 15000,
                StatusCode = 2,
                CreatedDate = DateTime.UtcNow.AddMinutes(-30).ToString("O"),
                CreatedDateUtc = DateTime.UtcNow.AddMinutes(-30)
            },
            new LegacyOrder
            {
                Id = 126,
                CustomerName = "Петрова Анна Сергеевна",
                Amount = 8200,
                StatusCode = 1,
                CreatedDate = DateTime.UtcNow.AddMinutes(-12).ToString("O"),
                CreatedDateUtc = DateTime.UtcNow.AddMinutes(-12)
            }
        };

        private static void Main()
        {
            var listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:5011/");
            listener.Start();

            Console.WriteLine("Legacy mock (1C-style SOAP/XML + optional JSON) at http://localhost:5011/");
            Console.WriteLine("SOAP POST http://localhost:5011/ws/orders.1cws  — GetChangedOrders (основной режим)");
            Console.WriteLine("GET  /health");
            Console.WriteLine("GET  /orders/changes?sinceUtc=...  — JSON (устаревший тестовый режим)");
            Console.WriteLine("POST /orders/simulate-update");
            Console.WriteLine("Press Ctrl+C to stop.");

            while (true)
            {
                var context = listener.GetContext();
                HandleRequest(context);
            }
        }

        private static void HandleRequest(HttpListenerContext context)
        {
            try
            {
                if (OneCSoapMockHandler.TryHandle(context.Request, context.Response))
                {
                    return;
                }

                var request = context.Request;
                var response = context.Response;
                var path = request.Url.AbsolutePath.ToLowerInvariant();

                if (request.HttpMethod == "GET" && path == "/health")
                {
                    WriteJson(response, new { status = "ok", service = "legacy-1c-soap-mock" });
                    return;
                }

                if (request.HttpMethod == "GET" && path == "/orders/changes")
                {
                    var sinceRaw = request.QueryString["sinceUtc"];
                    var since = ParseUtcOrDefault(sinceRaw, DateTime.UtcNow.AddDays(-365));
                    var changed = JsonOrders.Where(o => o.CreatedDateUtc > since).OrderBy(o => o.CreatedDateUtc).ToList();
                    WriteJson(response, changed);
                    return;
                }

                if (request.HttpMethod == "POST" && path == "/orders/simulate-update")
                {
                    OneCSoapMockHandler.SimulateFirstOrderUpdate();
                    var first = JsonOrders.First();
                    first.StatusCode = first.StatusCode == 0 ? 1 : 0;
                    first.CreatedDateUtc = DateTime.UtcNow;
                    first.CreatedDate = first.CreatedDateUtc.ToString("O");
                    WriteJson(response, new { status = "updated", id = first.Id, statusCode = first.StatusCode });
                    return;
                }

                response.StatusCode = (int)HttpStatusCode.NotFound;
                WriteJson(response, new { error = "endpoint_not_found" });
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                WriteJson(context.Response, new { error = "internal_error", message = ex.Message });
            }
            finally
            {
                context.Response.Close();
            }
        }

        private static DateTime ParseUtcOrDefault(string value, DateTime fallback)
        {
            if (DateTime.TryParse(value, out var parsed))
            {
                return parsed.ToUniversalTime();
            }

            return fallback;
        }

        private static void WriteJson(HttpListenerResponse response, object payload)
        {
            response.ContentType = "application/json; charset=utf-8";
            var json = JsonSerializer.Serialize(payload);
            var buffer = Encoding.UTF8.GetBytes(json);
            using (var stream = new MemoryStream(buffer))
            {
                response.ContentLength64 = stream.Length;
                stream.CopyTo(response.OutputStream);
            }
        }
    }
}
