-- Отчёт служебной БД для раздела 3.4 (подключение к БД sysync).
-- Перед запуском узнайте число заказов в legacy:
--   select count(*) from orders;   -- в БД legacy

select count(*) as jobs_total from sync_jobs;
select status, count(*) as jobs_by_status from sync_jobs group by status order by status;

select count(*) as errors_total from sync_errors;

select count(distinct source_entity_id) as synced_orders
from id_mappings
where source_name = 'legacy-orders';

select source_name, last_updated_at_utc, updated_at_utc
from sync_checkpoints;

-- Пример расчёта успешности при 500 заказах в legacy:
-- round(100.0 * <synced_orders> / 500, 1) as uspeshnost_procent;
