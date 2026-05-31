using Legacy.Adapters;
using Shared.Contracts;
using Sync.Persistence;
using Sync.Target.Bitrix24;
using Sync.Transform;
using System;
using System.Linq;
using System.Threading;

namespace Sync.Orchestration
{
    /// <summary>Координация pipeline: Legacy → проверка → Transform → Target → Journal/Checkpoint.</summary>
    public sealed class SyncOrchestrator
    {
        private const string SourceName = "legacy-orders";
        private const string EntityType = "order";
        private const string TargetName = "modern-api";

        private readonly ILegacySource _legacySource;
        private readonly IOrderTransformer _transformer;
        private readonly ITargetSystemClient _targetClient;
        private readonly ISyncCheckpointStore _checkpointStore;
        private readonly ISyncJournal _journal;
        private readonly IIdMappingStore _idMappings;
        private readonly int _maxRetryAttempts;

        public SyncOrchestrator(
            ILegacySource legacySource,
            IOrderTransformer transformer,
            ITargetSystemClient targetClient,
            ISyncCheckpointStore checkpointStore,
            ISyncJournal journal,
            IIdMappingStore idMappings,
            int maxRetryAttempts = 3)
        {
            _legacySource = legacySource ?? throw new ArgumentNullException(nameof(legacySource));
            _transformer = transformer ?? throw new ArgumentNullException(nameof(transformer));
            _targetClient = targetClient ?? throw new ArgumentNullException(nameof(targetClient));
            _checkpointStore = checkpointStore ?? throw new ArgumentNullException(nameof(checkpointStore));
            _journal = journal ?? throw new ArgumentNullException(nameof(journal));
            _idMappings = idMappings ?? throw new ArgumentNullException(nameof(idMappings));
            _maxRetryAttempts = maxRetryAttempts < 1 ? 1 : maxRetryAttempts;
        }

        public bool RunIteration()
        {
            ComponentDemoLog.Banner(
                "—",
                "Координация pipeline (Sync.Orchestration)",
                "Один цикл: Legacy → Transform → Target → Journal / Checkpoint");

            var jobId = _journal.BeginJob(SourceName);

            try
            {
                var sinceUtc = _checkpointStore.GetLastUpdatedAtUtc();
                ComponentDemoLog.Step("—", "Checkpoint sinceUtc = " + sinceUtc.ToString("O"));
                Console.WriteLine();

                var changedOrders = _legacySource.GetChangedOrders(sinceUtc);

                if (!changedOrders.Any())
                {
                    Console.WriteLine("[INFO] No new orders.");
                    _journal.CompleteJob(jobId, "No changes.");
                    return true;
                }

                Console.WriteLine("[INFO] Received " + changedOrders.Count + " changed orders.");
                var maxUpdatedAt = sinceUtc;
                var processed = 0;
                var dataErrors = 0;
                var connectionErrors = 0;

                foreach (var order in changedOrders.OrderBy(x => x.CreatedDateUtc))
                {
                    var entityId = order.Id.ToString();

                    if (!LegacyOrderValidator.TryValidate(order, out var validationError))
                    {
                        dataErrors++;
                        _journal.RecordError(jobId, SourceName, EntityType, entityId, validationError);
                        Console.WriteLine("[WARN] Invalid order " + entityId + ": " + validationError);
                        continue;
                    }

                    var message = _transformer.ToSyncMessage(order);
                    _journal.RecordPending(jobId, SourceName, EntityType, entityId, "orderStatus=" + message.Status);

                    var result = UpsertWithRetry(message);

                    if (!result.IsSuccess)
                    {
                        if (result.Outcome == SyncOutcome.TransientError)
                        {
                            connectionErrors++;
                        }
                        else
                        {
                            dataErrors++;
                        }

                        _journal.RecordError(jobId, SourceName, EntityType, entityId, result.Message);
                        _journal.FailJob(jobId, "Stopped on order " + entityId);
                        Console.WriteLine("[WARN] Failed to sync order " + entityId + ". Will retry in next cycle.");
                        return false;
                    }

                    if (!string.IsNullOrWhiteSpace(result.TargetEntityId))
                    {
                        _idMappings.SaveMapping(SourceName, entityId, TargetName, result.TargetEntityId);
                        ComponentDemoLog.Step("5", "id_mappings: legacy " + entityId + " → " + TargetName + " " + result.TargetEntityId);
                    }

                    _journal.RecordSuccess(
                        jobId,
                        SourceName,
                        EntityType,
                        entityId,
                        result.Outcome + "; status=" + message.Status + "; target=" + result.TargetEntityId);

                    Console.WriteLine("[SYNCED] #" + order.Id + " " + message.Status + " (" + message.TotalAmount + ")");
                    processed++;

                    if (order.CreatedDateUtc > maxUpdatedAt)
                    {
                        maxUpdatedAt = order.CreatedDateUtc;
                    }
                }

                _checkpointStore.SaveLastUpdatedAtUtc(maxUpdatedAt);
                _journal.CompleteJob(
                    jobId,
                    "Processed " + processed + " orders. Data errors: " + dataErrors + ". Connection errors: " + connectionErrors + ".");

                ComponentDemoLog.Banner("—", "Цикл завершён", "Обработано заказов: " + processed);
                Console.WriteLine();
                return true;
            }
            catch (Exception ex)
            {
                _journal.FailJob(jobId, ex.Message);
                throw;
            }
        }

        private SyncOperationResult UpsertWithRetry(SyncOrderMessage message)
        {
            SyncOperationResult lastResult = null;

            for (var attempt = 1; attempt <= _maxRetryAttempts; attempt++)
            {
                lastResult = _targetClient.Upsert(message);
                if (lastResult.IsSuccess || lastResult.Outcome == SyncOutcome.PermanentError)
                {
                    return lastResult;
                }

                if (attempt < _maxRetryAttempts)
                {
                    var delay = TimeSpan.FromSeconds(attempt);
                    Console.WriteLine("[RETRY] Order " + message.OrderId + ", attempt " + (attempt + 1) + " in " + delay.TotalSeconds + "s");
                    Thread.Sleep(delay);
                }
            }

            return lastResult;
        }
    }
}
