# Соответствие реализации главе 3 ВКР

## 3.1 Модули системы

| Модуль (ВКР) | Проект | Интерфейс / класс |
|--------------|--------|-------------------|
| Получение данных из legacy | `Legacy.Adapters` | `ILegacySource`, `PostgresLegacySource`, `HttpLegacySource` |
| Преобразование данных | `Sync.Transform` | `IOrderTransformer`, `LegacyOrderTransformer`, `LegacyStatusMapper` |
| Взаимодействие с API современной системы | `Sync.Target.Bitrix24` | `ITargetSystemClient`, `ModernRestClient` (HttpClient) |
| Журналирование операций | `Sync.Persistence` | `ISyncJournal`, `PostgresSyncJournal` |
| Служебная БД PostgreSQL | `db/001_sync_schema.sql` | `sync_jobs`, `sync_checkpoints`, `sync_errors`, `id_mappings` |
| Координация pipeline | `Sync.Orchestration` | `SyncOrchestrator` |
| Хост | `Sync.Service` | `Program.cs` |

## 3.2 Исходные данные

Скрипты: `db/002_legacy_demo_schema.sql`, `db/003_legacy_seed.sql`.

Таблицы: `customers`, `orders` (поля согласно таблицам 3.2; `created_date_utc` — техническое поле для инкрементальной выборки).

Пример legacy JSON (REST mock): `id`, `customerName`, `amount`, `statusCode`.

## 3.3 Преобразование и передача

Соответствие статусов: `LegacyStatusMapper` (0→New, 1→Processing, 2→Completed, 3→Cancelled).

Результат преобразования (`SyncOrderMessage`): `orderId`, `customerName`, `totalAmount`, `status`.

Алгоритм в `SyncOrchestrator`: получение → `LegacyOrderValidator` → преобразование → JSON → HTTP POST → журнал; при сбое — повтор до `SyncMaxRetryAttempts`.

## 3.4 Эксперименты

После `003_legacy_seed.sql`: 100 клиентов, 500 заказов. Статистику успешности снимайте по `sync_jobs` / `sync_errors` и логам `Sync.Service`.

## 3.5 Сравнение подходов

См. таблицу в тексте ВКР; реализация соответствует строке «Разработанная система» (API, журналирование, промежуточный слой).
