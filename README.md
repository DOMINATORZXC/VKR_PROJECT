# SySync — интеграционная система синхронизации данных (ВКР)

Шаблон выпускной квалификационной работы: синхронизация данных между **legacy-системой (PostgreSQL)** и **современной системой (REST API)**.

- C# / .NET Framework 4.8
- PostgreSQL (legacy + служебная БД)
- Модульная архитектура (глава 3)

Подробное соответствие главе 3: [docs/THESIS_CH3.md](docs/THESIS_CH3.md).

## Архитектура (5 компонентов)

| Компонент | Проект | Интерфейс |
|-----------|---------|-----------|
| 1. Legacy | `Legacy.Adapters` | `ILegacySource` |
| 2. Преобразование | `Sync.Transform` | `IOrderTransformer` |
| 3. Современная система | `Sync.Target.Bitrix24` | `ITargetSystemClient` |
| 4. Журналирование | `Sync.Persistence` | `ISyncJournal` |
| 5. Служебная БД | `Sync.Persistence` + `db/001_*` | `ISyncCheckpointStore`, `IIdMappingStore` |

Координация: `Sync.Orchestration` (`SyncOrchestrator`). Хост: `Sync.Service`.

## Модель данных (глава 3.2)

**Legacy:** `customers` (FullName, Phone, Email), `orders` (CustomerId, Amount, StatusCode, CreatedDate).

**Коды статусов:** 0 Новый, 1 В обработке, 2 Выполнен, 3 Отменен.

**После преобразования (JSON):** `orderId`, `customerName`, `totalAmount`, `status` (New / Processing / Completed / Cancelled).

## PostgreSQL

```sql
create user sysync with password 'sysync';
create database legacy owner sysync;
create database sysync owner sysync;
```

```bash
psql -U sysync -d legacy -f db/002_legacy_demo_schema.sql
psql -U sysync -d legacy -f db/003_legacy_seed.sql
psql -U sysync -d sysync -f db/001_sync_schema.sql
```

Настройки в `src/Sync.Service/App.config`:

- `LegacyPostgresConnectionString` — БД legacy
- `PostgresConnectionString` — служебная БД синхронизации
- `LegacySource` — `Postgres` (по умолчанию) или `Http` (mock API)
- `ModernApiUrl` — REST современной системы
- `SyncMaxRetryAttempts` — повторы при ошибке соединения (глава 3.3)

## Запуск

1. Применить SQL-скрипты (см. выше).
2. Запустить `Sync.Service`.
3. Для HTTP-режима: `LegacySource=Http`, запустить `Legacy.MockApi`, вызвать `POST /orders/simulate-update`.

## Демо без второго API

`ModernRestClient` при недоступности `ModernApiUrl` работает в stub-режиме (запись в журнал и checkpoint сохраняются).

## Структура

- `db/001_sync_schema.sql` — служебные таблицы
- `db/002_legacy_demo_schema.sql` — legacy customers/orders
- `db/003_legacy_seed.sql` — 100 клиентов, 500 заказов
- `src/Legacy.Adapters/PostgresLegacySource.cs` — чтение из legacy PostgreSQL
- `src/Sync.Transform/LegacyStatusMapper.cs` — таблица статусов
- `src/Sync.Target.Bitrix24/ModernRestClient.cs` — HttpClient → REST
