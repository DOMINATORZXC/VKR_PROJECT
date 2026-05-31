# SySync — интеграционная система синхронизации данных (ВКР)

Шаблон выпускной квалификационной работы: синхронизация данных между **legacy-системой (SOAP/XML, имитация 1С:Предприятие 8)** и **современной системой (REST API, JSON)**.

- C# / .NET Framework 4.8
- SOAP 1.1 + XML (legacy, стиль 1С) → JSON (современная система)
- PostgreSQL (служебная БД синхронизации; legacy PostgreSQL — опционально)
- Модульная архитектура (глава 3)

Подробное соответствие главе 3: [docs/THESIS_CH3.md](docs/THESIS_CH3.md) (в т.ч. [аналоги 1С↔Битрикс24 и обоснование подхода](docs/THESIS_CH3.md#36-аналоги-на-рынке-и-обоснование-выбора-подхода)).  
Схема компонентов и потоки данных: [docs/COMPONENT_INTERACTION.md](docs/COMPONENT_INTERACTION.md).

## Архитектура (5 компонентов)

| Компонент | Проект | Интерфейс |
|-----------|---------|-----------|
| 1. Legacy | `Legacy.Adapters` | `ILegacySource` (`SoapLegacySource` — основной) |
| 2. Преобразование | `Sync.Transform` | `IOrderTransformer` |
| 3. Современная система | `Sync.Target.Bitrix24` | `ITargetSystemClient` |
| 4. Журналирование | `Sync.Persistence` | `ISyncJournal` |
| 5. Служебная БД | `Sync.Persistence` + `db/001_*` | `ISyncCheckpointStore`, `IIdMappingStore` |

Координация: `Sync.Orchestration` (`SyncOrchestrator`). Хост: `Sync.Service`.

## Модель данных (глава 3.2)

**Legacy (SOAP/XML, 1С):** документ `DocumentObject.ЗаказКлиента` — `Ref`, `Контрагент`, `СуммаДокумента`, `Статус`, `Дата` (см. [docs/samples/legacy_soap_response.xml](docs/samples/legacy_soap_response.xml)).

**Legacy (PostgreSQL, опционально):** `customers`, `orders` — для режима `LegacySource=Postgres`.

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
# для уже развёрнутой БД без sync_entity_log:
# psql -U sysync -d sysync -f db/005_sync_entity_log.sql
```

Настройки в `src/Sync.Service/App.config`:

- `LegacySource` — `Soap` (по умолчанию), `Http` (JSON mock) или `Postgres`
- `LegacySoapUrl` — endpoint SOAP (например `http://localhost:5011/ws/orders.1cws`)
- `LegacySoapAction` — SOAPAction (пусто = стандарт 1С GetChangedOrders)
- `LegacyPostgresConnectionString` — только для `LegacySource=Postgres`
- `PostgresConnectionString` — служебная БД синхронизации
- `ModernApiUrl` — REST современной системы
- `SyncMaxRetryAttempts` — повторы при ошибке соединения (глава 3.3)

## Запуск

1. Применить SQL-скрипты служебной БД (`db/001_sync_schema.sql`).
2. Запустить `Legacy.MockApi` (имитация SOAP веб-сервиса 1С, порт 5011).
3. Запустить `Modern.MockApi` (имитация REST Битрикс24, порт 5020).
4. Запустить `Sync.Service` с `--once` для одного цикла демонстрации.
5. **Скриншоты для ВКР:** пошагово в [docs/DEMO_VKR.md](docs/DEMO_VKR.md).

```powershell
dotnet run --project src\Legacy.MockApi\Legacy.MockApi.csproj
dotnet run --project src\Modern.MockApi\Modern.MockApi.csproj
dotnet run --project src\Sync.Service\Sync.Service.csproj -- --once
```

## Демо без второго API

`ModernRestClient` при недоступности `ModernApiUrl` работает в stub-режиме (запись в журнал и checkpoint сохраняются).

## Структура

- `db/001_sync_schema.sql` — служебные таблицы (`sync_jobs`, `sync_entity_log`, `sync_errors`, …)
- `db/005_sync_entity_log.sql` — миграция журнала статусов записей
- `db/006_sync_journal_queries.sql` — примеры SQL для просмотра журнала
- `db/002_legacy_demo_schema.sql` — legacy customers/orders
- `db/003_legacy_seed.sql` — 100 клиентов, 500 заказов
- `src/Legacy.Adapters/SoapLegacySource.cs` — SOAP/XML запрос и разбор ответа 1С
- `src/Legacy.Adapters/Soap/SoapOrderResponseParser.cs` — XML → `LegacyOrder`
- `src/Legacy.MockApi/OneCSoapMockHandler.cs` — mock SOAP веб-сервиса 1С
- `src/Legacy.Adapters/PostgresLegacySource.cs` — опционально: legacy PostgreSQL
- `src/Sync.Transform/LegacyStatusMapper.cs` — таблица статусов
- `src/Sync.Target.Bitrix24/ModernRestClient.cs` — HttpClient → REST
