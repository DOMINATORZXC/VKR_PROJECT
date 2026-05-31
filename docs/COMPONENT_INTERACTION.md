# Схема взаимодействия компонентов и потоки данных

Документ описывает логику обмена данными между модулями интеграционной системы SySync (глава 3 ВКР). Координацию выполняет `SyncOrchestrator` (`Sync.Orchestration`); хост — `Sync.Service`.

## Алгоритм (4 шага)

1. **Извлечение** — данные запрашиваются у legacy SOAP/XML веб-сервиса (имитация 1С:Предприятие 8; опционально PostgreSQL или JSON mock).
2. **Преобразование** — legacy-модель проверяется и преобразуется в сообщение для современной системы.
3. **Передача** — сообщение сериализуется в JSON и отправляется по REST API.
4. **Журналирование** — результат фиксируется в служебной БД; при ошибке запись переводится в состояние `failed` и может быть обработана повторно на следующем цикле.

---

## Рисунок: компоненты и потоки данных

```mermaid
flowchart TB
    subgraph legacy ["Устаревшая система (имитация 1С)"]
        LSOAP["SOAP/XML веб-сервис<br/>Legacy.MockApi /ws/orders.1cws"]
        LDB[("PostgreSQL legacy<br/>опционально")]
        LAPI["HTTP JSON mock<br/>опционально"]
    end

    subgraph sync ["Интеграционная система SySync"]
        ORCH["SyncOrchestrator<br/>(координация)"]
        ADP["Legacy.Adapters<br/>SoapLegacySource"]
        TRF["Sync.Transform<br/>IOrderTransformer"]
        TGT["Sync.Target.Bitrix24<br/>ITargetSystemClient"]
        JRN["Sync.Persistence<br/>ISyncJournal"]
        SDB[("Служебная PostgreSQL<br/>sync_*")]
    end

    subgraph modern ["Современная система"]
        API["REST API<br/>ModernApiUrl"]
    end

  ORCH -->|"① sinceUtc: DateTime"| ADP
  ADP -->|"① SOAP POST GetChangedOrders"| LSOAP
  LSOAP -->|"① SOAP/XML ответ"| ADP
  ADP -->|"① XML parse → LegacyOrder[]"| ORCH
  ADP -.->|"① SQL (Postgres режим)"| LDB
  ADP -.->|"① JSON (Http режим)"| LAPI
  ADP -->|"① LegacyOrder[]"| ORCH

  ORCH -->|"② LegacyOrder"| TRF
  TRF -->|"② SyncOrderMessage"| ORCH

  ORCH -->|"③ SyncOrderMessage → JSON"| TGT
  TGT -->|"③ HTTP POST/PUT"| API
  API -->|"③ HTTP + SyncOperationResult"| TGT
  TGT -->|"③ SyncOperationResult"| ORCH

  ORCH -->|"④ jobId, entityId, status, details"| JRN
  JRN -->|"④ INSERT/UPDATE"| SDB

  ORCH <-->|"контрольная метка sinceUtc"| SDB
  ORCH <-->|"id_mappings при успехе"| SDB
```

---

## Пояснение потоков по шагам

### Шаг 1. Извлечение из устаревшей системы (SOAP/XML)

| | |
|---|---|
| **Компонент** | `Legacy.Adapters` (`SoapLegacySource` — основной; также `PostgresLegacySource`, `HttpLegacySource`) |
| **Вход (запрос)** | `sinceUtc` — момент последней успешной синхронизации из `sync_checkpoints` |
| **Передача по сети** | SOAP 1.1, `Content-Type: text/xml`, операция `GetChangedOrders` |
| **Действие** | Формирование SOAP-конверта → POST → разбор XML-ответа (`SoapOrderResponseParser`) |
| **Выход (данные)** | Список объектов `LegacyOrder` |

**Пример SOAP-запроса:** [samples/legacy_soap_request.xml](samples/legacy_soap_request.xml)

**Маппинг XML (1С) → `LegacyOrder`:**

| XML (1С) | LegacyOrder | Примечание |
|----------|-------------|------------|
| `Ref` / `Ссылка` | `Id` | Идентификатор документа |
| `Контрагент` | `CustomerName` | Покупатель |
| `СуммаДокумента` | `Amount` | Сумма заказа |
| `Статус` | `StatusCode` | 0–3 (как в УТ) |
| `Дата` | `CreatedDate`, `CreatedDateUtc` | Для checkpoint |

**Пример SOAP-ответа:** [samples/legacy_soap_response.xml](samples/legacy_soap_response.xml)

---

### Шаг 2. Преобразование

| | |
|---|---|
| **Компонент** | `Sync.Transform` (`LegacyOrderTransformer`, `LegacyOrderValidator`, `LegacyStatusMapper`) |
| **Вход** | Один `LegacyOrder` |
| **Действие** | Валидация; маппинг кодов статуса; нормализация строк |
| **Выход** | `SyncOrderMessage` — внутреннее сообщение для целевой системы |

**Соответствие полей:**

| LegacyOrder | SyncOrderMessage | Примечание |
|-------------|------------------|------------|
| `Id` | `orderId` | Идентификатор заказа |
| `CustomerName` | `customerName` | Trim |
| `Amount` | `totalAmount` | Сумма заказа |
| `StatusCode` 0–3 | `status` | New / Processing / Completed / Cancelled |
| `CreatedDateUtc` | `sourceUpdatedAtUtc` | Для checkpoint (не в JSON API) |

При ошибке валидации преобразование не выполняется; оркестратор сразу переводит запись в журнале в `failed`.

---

### Шаг 3. Отправка в современную систему по API

| | |
|---|---|
| **Компонент** | `Sync.Target.Bitrix24` (`ModernRestClient`) |
| **Вход** | `SyncOrderMessage` |
| **Передача по сети** | JSON-тело HTTP-запроса |

**Пример JSON (тело запроса):**

```json
{
  "orderId": 125,
  "customerName": "Иванов Иван Иванович",
  "totalAmount": 15000.00,
  "status": "Completed"
}
```

| | |
|---|---|
| **Ответ** | `SyncOperationResult`: `Outcome` (Success / Created / Updated / …), `TargetEntityId`, `Message` |
| **Повторы** | При `TransientError` — до `SyncMaxRetryAttempts` с задержкой; checkpoint не сдвигается |

Перед отправкой оркестратор вызывает `RecordPending` — в журнале статус **ожидает синхронизации** (`pending`).

---

### Шаг 4. Сохранение результата в базе журналирования

| | |
|---|---|
| **Компонент** | `Sync.Persistence` (`PostgresSyncJournal`) |
| **Служебная БД** | PostgreSQL (`PostgresConnectionString`) |

**Что записывается:**

| Событие | Таблица | Содержимое |
|---------|---------|------------|
| Старт цикла | `sync_jobs` | `status=running`, время начала |
| Запись в обработке | `sync_entity_log` | `sync_status=pending`, `entity_type=order`, `entity_id`, `job_id` |
| Успех | `sync_entity_log` | `sync_status=synced`, `details` (исход, target id) |
| | `id_mappings` | связь legacy id → id в современной системе |
| Ошибка | `sync_entity_log` | `sync_status=failed`, текст в `details` |
| | `sync_errors` | история ошибок по записи |
| Конец цикла | `sync_jobs` | `status=completed` или `failed` |
| Успешный проход пакета | `sync_checkpoints` | новое значение `last_updated_at_utc` |

**Статусы синхронизации записи** (`sync_entity_log.sync_status`):

| Значение | Смысл |
|----------|--------|
| `pending` | Ожидает / выполняется передача |
| `synced` | Успешно синхронизировано |
| `failed` | Завершено с ошибкой |

---

## Повторная обработка при ошибке

```mermaid
stateDiagram-v2
    [*] --> pending: RecordPending
    pending --> synced: API успех, RecordSuccess
    pending --> failed: ошибка API/валидации, RecordError
    failed --> pending: новый цикл, заказ снова в выборке
    synced --> pending: повторная выборка при изменении в legacy
```

- **Checkpoint не обновляется**, если цикл остановлен из‑за ошибки передачи — заказ снова попадает в `GetChangedOrders(sinceUtc)`.
- На следующем цикле статус в `sync_entity_log` снова устанавливается в `pending`, выполняется повторная отправка.
- Ошибки валидации (`failed`) не блокируют весь job: обработка продолжается для следующих заказов.

---

## Сводная таблица «шаг → что передаётся»

| Шаг | Откуда → куда | Структура данных |
|-----|----------------|------------------|
| 1 | Legacy → Adapters → Orchestrator | `LegacyOrder[]` |
| 2 | Orchestrator → Transform → Orchestrator | `LegacyOrder` → `SyncOrderMessage` |
| 3 | Orchestrator → Target → Modern API | JSON (`orderId`, `customerName`, `totalAmount`, `status`) |
| 3↩ | Modern API → Target → Orchestrator | `SyncOperationResult` |
| 4 | Orchestrator → Journal → Service DB | статус `pending` / `synced` / `failed`, метаданные, маппинги |

---

## Соответствие коду

| Шаг | Класс / метод |
|-----|----------------|
| 1 | `SoapLegacySource.GetChangedOrders(sinceUtc)` → SOAP/XML → `LegacyOrder[]` |
| 2 | `IOrderTransformer.ToSyncMessage(order)` |
| 3 | `ITargetSystemClient.Upsert(message)` |
| 4 | `ISyncJournal.RecordPending` / `RecordSuccess` / `RecordError` |
| Координация | `SyncOrchestrator.RunIteration()` |

См. также: [THESIS_CH3.md](THESIS_CH3.md), [006_sync_journal_queries.sql](../db/006_sync_journal_queries.sql).
