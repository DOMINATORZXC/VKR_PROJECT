using Legacy.Adapters;
using Sync.Orchestration;
using Sync.Persistence;
using Sync.Target.Bitrix24;
using Sync.Transform;
using System;
using System.Configuration;
using System.IO;
using System.Threading;

namespace Sync.Service
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            var runOnce = HasFlag(args, "--once") || IsTrue(ConfigurationManager.AppSettings["SyncRunOnce"]);

            var legacySourceMode = (ConfigurationManager.AppSettings["LegacySource"] ?? "Soap").Trim();
            var legacyBaseUrl = ConfigurationManager.AppSettings["LegacyBaseUrl"] ?? "http://localhost:5011";
            var legacySoapUrl = ConfigurationManager.AppSettings["LegacySoapUrl"]
                ?? legacyBaseUrl.TrimEnd('/') + "/ws/orders.1cws";
            var legacySoapAction = ConfigurationManager.AppSettings["LegacySoapAction"];
            var legacyPostgresConnectionString = ConfigurationManager.AppSettings["LegacyPostgresConnectionString"];
            var modernApiUrl = RequiredSetting("ModernApiUrl");
            var pollIntervalSeconds = IntSetting("PollIntervalSeconds", 10);
            var maxRetryAttempts = IntSetting("SyncMaxRetryAttempts", 3);

            var syncSourceName = ConfigurationManager.AppSettings["SyncSourceName"] ?? "legacy-orders";
            var postgresConnectionString = ConfigurationManager.AppSettings["PostgresConnectionString"];

            ILegacySource legacySource = CreateLegacySource(
                legacySourceMode,
                legacyBaseUrl,
                legacySoapUrl,
                legacySoapAction,
                legacyPostgresConnectionString);

            ISyncCheckpointStore checkpointStore;
            ISyncJournal journal;
            IIdMappingStore idMappingStore;

            if (!string.IsNullOrWhiteSpace(postgresConnectionString))
            {
                checkpointStore = new PostgresCheckpointStore(postgresConnectionString, syncSourceName);
                journal = new PostgresSyncJournal(postgresConnectionString);
                idMappingStore = new PostgresIdMappingStore(postgresConnectionString);
                Console.WriteLine("Persistence: PostgreSQL (service DB)");
            }
            else
            {
                var checkpointPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "checkpoint.json");
                checkpointStore = new FileCheckpointStore(checkpointPath);
                journal = new ConsoleSyncJournal();
                idMappingStore = new InMemoryIdMappingStore();
                Console.WriteLine("Persistence: file checkpoint + in-memory (set PostgresConnectionString for PostgreSQL)");
            }

            var stubWhenUnavailable = !IsFalse(ConfigurationManager.AppSettings["ModernApiStubOnFailure"]);
            using (var targetClient = new ModernRestClient(modernApiUrl, stubWhenUnavailable))
            {
                PrintDemoStartupBanner(legacySourceMode, legacySoapUrl, modernApiUrl, runOnce, stubWhenUnavailable);

                var orchestrator = new SyncOrchestrator(
                    legacySource,
                    new LegacyOrderTransformer(),
                    targetClient,
                    checkpointStore,
                    journal,
                    idMappingStore,
                    maxRetryAttempts);

                do
                {
                    try
                    {
                        orchestrator.RunIteration();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("[ERROR] " + ex.Message);
                    }

                    if (runOnce)
                    {
                        Console.WriteLine();
                        Console.WriteLine("Режим --once: один цикл выполнен. Сделайте скриншот и проверьте БД (см. docs/DEMO_VKR.md).");
                        break;
                    }

                    Thread.Sleep(TimeSpan.FromSeconds(pollIntervalSeconds));
                }
                while (true);
            }
        }

        private static void PrintDemoStartupBanner(
            string legacySourceMode,
            string legacySoapUrl,
            string modernApiUrl,
            bool runOnce,
            bool stubWhenUnavailable)
        {
            Console.WriteLine();
            Console.WriteLine("################################################################");
            Console.WriteLine("#  SySync — демонстрация для ВКР (5 компонентов + координатор) #");
            Console.WriteLine("################################################################");
            Console.WriteLine("  К1 Legacy (1С SOAP)     → " + (string.Equals(legacySourceMode, "Soap", StringComparison.OrdinalIgnoreCase) ? legacySoapUrl : legacySourceMode));
            Console.WriteLine("  К2 Transform            → LegacyOrderTransformer");
            Console.WriteLine("  К3 Modern (B24 REST)    → " + modernApiUrl);
            Console.WriteLine("  К4 Journal              → PostgreSQL sync_*");
            Console.WriteLine("  К5 Service DB           → checkpoints, id_mappings");
            Console.WriteLine("  Координатор             → SyncOrchestrator");
            Console.WriteLine("  Режим: " + (runOnce ? "один цикл (--once)" : "циклический опрос"));
            Console.WriteLine("  Stub при недоступности API: " + (stubWhenUnavailable ? "да" : "нет (нужен Modern.MockApi)"));
            Console.WriteLine("################################################################");
            Console.WriteLine();
        }

        private static bool HasFlag(string[] args, string flag)
        {
            for (var i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsTrue(string value)
        {
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "1", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFalse(string value)
        {
            return string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "0", StringComparison.OrdinalIgnoreCase);
        }

        private static ILegacySource CreateLegacySource(
            string mode,
            string legacyBaseUrl,
            string legacySoapUrl,
            string legacySoapAction,
            string legacyPostgresConnectionString)
        {
            if (string.Equals(mode, "Soap", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Legacy: SOAP/XML (1C-style) " + legacySoapUrl);
                return new SoapLegacySource(legacySoapUrl, legacySoapAction);
            }

            if (string.Equals(mode, "Http", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Legacy: HTTP JSON " + legacyBaseUrl);
                return new HttpLegacySource(legacyBaseUrl);
            }

            if (string.Equals(mode, "Postgres", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(legacyPostgresConnectionString))
                {
                    throw new InvalidOperationException(
                        "LegacySource=Postgres requires LegacyPostgresConnectionString in App.config.");
                }

                Console.WriteLine("Legacy: PostgreSQL");
                return new PostgresLegacySource(legacyPostgresConnectionString);
            }

            throw new InvalidOperationException(
                "Unknown LegacySource: " + mode + ". Use Soap, Http, or Postgres.");
        }

        private static string RequiredSetting(string key)
        {
            var value = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("Missing app setting: " + key);
            }

            return value;
        }

        private static int IntSetting(string key, int fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            if (int.TryParse(value, out var parsed))
            {
                return parsed;
            }

            return fallback;
        }
    }
}
