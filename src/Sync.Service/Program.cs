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
        private static void Main()
        {
            var legacySourceMode = (ConfigurationManager.AppSettings["LegacySource"] ?? "Postgres").Trim();
            var legacyBaseUrl = ConfigurationManager.AppSettings["LegacyBaseUrl"] ?? "http://localhost:5011";
            var legacyPostgresConnectionString = ConfigurationManager.AppSettings["LegacyPostgresConnectionString"];
            var modernApiUrl = RequiredSetting("ModernApiUrl");
            var pollIntervalSeconds = IntSetting("PollIntervalSeconds", 10);
            var maxRetryAttempts = IntSetting("SyncMaxRetryAttempts", 3);

            var syncSourceName = ConfigurationManager.AppSettings["SyncSourceName"] ?? "legacy-orders";
            var postgresConnectionString = ConfigurationManager.AppSettings["PostgresConnectionString"];

            ILegacySource legacySource = CreateLegacySource(legacySourceMode, legacyBaseUrl, legacyPostgresConnectionString);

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

            using (var targetClient = new ModernRestClient(modernApiUrl, stubWhenUnavailable: true))
            {
                var orchestrator = new SyncOrchestrator(
                    legacySource,
                    new LegacyOrderTransformer(),
                    targetClient,
                    checkpointStore,
                    journal,
                    idMappingStore,
                    maxRetryAttempts);

                Console.WriteLine("Sync service started (thesis pipeline).");
                Console.WriteLine("Legacy source: " + legacySourceMode);
                Console.WriteLine("Modern API: " + modernApiUrl);
                Console.WriteLine("Sync source: " + syncSourceName);
                Console.WriteLine("Max retries: " + maxRetryAttempts);

                while (true)
                {
                    try
                    {
                        orchestrator.RunIteration();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("[ERROR] " + ex.Message);
                    }

                    Thread.Sleep(TimeSpan.FromSeconds(pollIntervalSeconds));
                }
            }
        }

        private static ILegacySource CreateLegacySource(string mode, string legacyBaseUrl, string legacyPostgresConnectionString)
        {
            if (string.Equals(mode, "Http", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Legacy: HTTP " + legacyBaseUrl);
                return new HttpLegacySource(legacyBaseUrl);
            }

            if (string.IsNullOrWhiteSpace(legacyPostgresConnectionString))
            {
                throw new InvalidOperationException(
                    "LegacySource=Postgres requires LegacyPostgresConnectionString in App.config.");
            }

            Console.WriteLine("Legacy: PostgreSQL");
            return new PostgresLegacySource(legacyPostgresConnectionString);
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
