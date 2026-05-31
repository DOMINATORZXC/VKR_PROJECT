# Демонстрация для ВКР: скриншоты по компонентам

Пошаговая инструкция, как запустить SySync и снять **наглядные** скриншоты для главы 3 (каждый из 5 компонентов + координатор + служебная БД).

## Что понадобится

- Windows, .NET SDK (сборка `net48`)
- PostgreSQL со схемой `db/001_sync_schema.sql` (БД `sysync`)
- Три окна терминала (или вкладки): **Legacy.MockApi**, **Modern.MockApi**, **Sync.Service**
- Опционально: pgAdmin / DBeaver для скриншота таблиц

## Подготовка (один раз)

### 1. Служебная БД

```bash
psql -U postgres -d sysync -f "c:\Program Files (x86)\SySync\db\001_sync_schema.sql"
```

Проверьте `PostgresConnectionString` в `src/Sync.Service/App.config`.

### 2. Сборка

```powershell
cd "c:\Program Files (x86)\SySync"
dotnet build SySync.slnx -c Debug
```

### 3. Сброс перед демонстрацией

Чтобы заказы снова попали в выборку:

```powershell
.\scripts\demo-reset-db.ps1 -User postgres -Database sysync
```

Или вручную: `db/004_reset_sync_for_retest.sql`.

---

## Запуск демонстрации (порядок важен)

### Окно 1 — Компонент 1 (Legacy, mock 1С)

```powershell
dotnet run --project "src\Legacy.MockApi\Legacy.MockApi.csproj"
```

Должно появиться: `Legacy mock (1C-style SOAP/XML)` и адрес `http://localhost:5011/ws/orders.1cws`.

**Скриншот 1:** окно Legacy.MockApi после старта (рис. «Имитация веб-сервиса 1С»).

---

### Окно 2 — Компонент 3 (Modern, mock Битрикс24)

```powershell
dotnet run --project "src\Modern.MockApi\Modern.MockApi.csproj"
```

Должно появиться: `имитация Битрикс24 CRM`, порт `5020`.

**Скриншот 2:** окно Modern.MockApi после старта.

> В `App.config` для демо: `ModernApiStubOnFailure=false` — иначе при отсутствии mock успех будет «фальшивым» (stub).

---

### Окно 3 — Координатор + К2–К5 (Sync.Service)

Один цикл (удобно для скриншотов):

```powershell
dotnet run --project "src\Sync.Service\Sync.Service.csproj" -- --once
```

Или без аргумента, если в `App.config` стоит `SyncRunOnce=true`.

**Скриншот 3:** стартовый баннер SySync (таблица компонентов К1–К5).

**Скриншот 4:** блок **КОМПОНЕНТ —. Координация pipeline** и checkpoint.

**Скриншот 5:** блок **КОМПОНЕНТ 1** — SOAP XML запрос и список заказов.

**Скриншот 6:** блок **КОМПОНЕНТ 2** — маппинг полей и статуса.

**Скриншот 7:** блок **КОМПОНЕНТ 3** в окне Sync.Service — JSON и ответ API.

**Скриншот 8:** то же обращение в **окне Modern.MockApi** (поля TITLE, OPPORTUNITY — модель CRM).

**Скриншот 9:** строки **К4** (`sync_entity_log`: pending → synced) и **К5** (checkpoint, id_mappings).

**Скриншот 10:** сообщение `Режим --once: один цикл выполнен`.

Вернитесь в **окно 1**: при запросе должен был появиться блок **КОМПОНЕНТ 1** на стороне сервера 1С (приём SOAP).

---

## Скриншоты служебной БД (Компонент 4 и 5)

В pgAdmin / DBeaver выполните запросы из `db/006_sync_journal_queries.sql`.

**Скриншот 11:** `sync_entity_log` — статусы `pending` / `synced`.

**Скриншот 12:** `sync_jobs` — один завершённый job.

**Скриншот 13:** `sync_checkpoints` — `last_updated_at_utc`.

**Скриншот 14:** `id_mappings` — связь legacy id → `B24-DEAL-*`.

Пример быстрого запроса:

```sql
select entity_id, sync_status, details, updated_at_utc
from sync_entity_log
order by updated_at_utc desc;
```

---

## Таблица для подписей рисунков в ВКР

| № рис. | Что снять | Компонент / раздел |
|--------|-----------|-------------------|
| 1 | Legacy.MockApi, старт | К1 — имитация 1С |
| 2 | Modern.MockApi, старт | К3 — имитация Битрикс24 |
| 3 | Sync.Service, баннер К1–К5 | Общая схема |
| 4 | Координатор + checkpoint | Sync.Orchestration |
| 5 | SOAP XML запрос/ответ | К1 — извлечение |
| 6 | Маппинг LegacyOrder → JSON | К2 — Transform |
| 7 | POST JSON в Sync.Service | К3 — передача |
| 8 | Приём в Modern.MockApi | К3 — целевая система |
| 9 | Журнал К4, id_mappings К5 | Persistence |
| 10 | Завершение --once | Итог цикла |
| 11–14 | Таблицы PostgreSQL | К4–К5 — служебная БД |

---

## Дополнительно: ошибка валидации (опционально)

В `OneCSoapMockHandler` можно временно подставить заказ с `Статус=9` или пустым контрагентом — в логе появится **К4 failed** без остановки всего job (для заказов с ошибкой API сценарий другой).

---

## Диаграмма окон

```
┌─────────────────────┐     SOAP      ┌─────────────────────┐
│  Legacy.MockApi     │ ◄──────────── │   Sync.Service      │
│  (К1, порт 5011)    │ ────────────► │   Координатор+К2–К5 │
└─────────────────────┘               └──────────┬──────────┘
                                                 │ JSON POST
                                                 ▼
                                    ┌─────────────────────┐
                                    │  Modern.MockApi     │
                                    │  (К3, порт 5020)    │
                                    └─────────────────────┘
                                                 │
                                    ┌────────────▼────────────┐
                                    │  PostgreSQL (sysync)    │
                                    │  sync_jobs, sync_*      │
                                    └─────────────────────────┘
```

---

## Частые проблемы

| Симптом | Решение |
|---------|---------|
| `No new orders` | Выполните `demo-reset-db.ps1` и перезапустите mock |
| Stub вместо HTTP | Запустите Modern.MockApi, `ModernApiStubOnFailure=false` |
| Ошибка PostgreSQL | Проверьте `PostgresConnectionString`, схему `001_sync_schema.sql` |
| HttpListener 5011/5020 занят | Закройте старые процессы mock или смените порт |

См. также: [COMPONENT_INTERACTION.md](COMPONENT_INTERACTION.md), [THESIS_CH3.md](THESIS_CH3.md).
