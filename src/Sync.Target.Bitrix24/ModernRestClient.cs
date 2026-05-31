using Shared.Contracts;
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Sync.Target.Bitrix24
{
    /// <summary>
    /// Компонент 3: передача данных в современную систему через REST API (HttpClient, глава 3.3).
    /// </summary>
    public sealed class ModernRestClient : ITargetSystemClient, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiUrl;
        private readonly bool _stubWhenUnavailable;

        public ModernRestClient(string apiUrl, bool stubWhenUnavailable = true)
        {
            if (string.IsNullOrWhiteSpace(apiUrl))
            {
                throw new ArgumentException("Modern API URL is required.", nameof(apiUrl));
            }

            _apiUrl = apiUrl.TrimEnd('/');
            _stubWhenUnavailable = stubWhenUnavailable;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        }

        public SyncOperationResult Upsert(SyncOrderMessage message)
        {
            var json = JsonSerializer.Serialize(message);
            ComponentDemoLog.Banner("3", "Современная система (REST → Битрикс24)", "HTTP POST JSON на целевой API");
            ComponentDemoLog.Step("3", "POST " + _apiUrl);
            ComponentDemoLog.Data("3", "JSON", json);

            try
            {
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                using (var response = _httpClient.PostAsync(_apiUrl, content).GetAwaiter().GetResult())
                {
                    var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    if (response.IsSuccessStatusCode)
                    {
                        var targetId = TryParseTargetId(body) ?? ("modern-" + message.OrderId);
                        ComponentDemoLog.Step("3", "Ответ API: HTTP " + (int)response.StatusCode);
                        ComponentDemoLog.Data("3", "targetEntityId", targetId);
                        Console.WriteLine();

                        return new SyncOperationResult
                        {
                            Outcome = SyncOutcome.Created,
                            TargetEntityId = targetId,
                            Message = "HTTP " + (int)response.StatusCode + ": " + body
                        };
                    }

                    if ((int)response.StatusCode >= 500)
                    {
                        return new SyncOperationResult
                        {
                            Outcome = SyncOutcome.TransientError,
                            Message = "HTTP " + (int)response.StatusCode + ": " + body
                        };
                    }

                    return new SyncOperationResult
                    {
                        Outcome = SyncOutcome.PermanentError,
                        Message = "HTTP " + (int)response.StatusCode + ": " + body
                    };
                }
            }
            catch (HttpRequestException ex)
            {
                if (_stubWhenUnavailable)
                {
                    return StubSuccess(message, "Stub after connection error: " + ex.Message);
                }

                return new SyncOperationResult
                {
                    Outcome = SyncOutcome.TransientError,
                    Message = ex.Message
                };
            }
            catch (Exception ex) when (ex is TaskCanceledException || ex is OperationCanceledException)
            {
                return new SyncOperationResult
                {
                    Outcome = SyncOutcome.TransientError,
                    Message = ex.Message
                };
            }
        }

        private static string TryParseTargetId(string responseBody)
        {
            if (string.IsNullOrWhiteSpace(responseBody))
            {
                return null;
            }

            try
            {
                using (var doc = JsonDocument.Parse(responseBody))
                {
                    if (doc.RootElement.TryGetProperty("result", out var result))
                    {
                        return result.ValueKind == JsonValueKind.String
                            ? result.GetString()
                            : result.ToString();
                    }
                }
            }
            catch
            {
                // ignore
            }

            return null;
        }

        private static SyncOperationResult StubSuccess(SyncOrderMessage message, string details)
        {
            ComponentDemoLog.Step("3", "STUB: API недоступен, имитация успеха (запустите Modern.MockApi для реального HTTP)");
            Console.WriteLine();
            return new SyncOperationResult
            {
                Outcome = SyncOutcome.Created,
                TargetEntityId = "stub-" + message.OrderId,
                Message = details
            };
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}
