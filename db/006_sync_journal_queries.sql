-- Примеры запросов к журналу операций синхронизации (служебная БД sysync).

-- Текущий статус по каждой записи
select
    source_name,
    entity_type,
    entity_id,
    sync_status,
    details,
    updated_at_utc
from sync_entity_log
order by updated_at_utc desc;

-- Сводка по статусам
select sync_status, count(*) as record_count
from sync_entity_log
group by sync_status
order by sync_status;

-- Записи с ошибкой (текущий статус failed)
select entity_id, details, updated_at_utc
from sync_entity_log
where sync_status = 'failed'
order by updated_at_utc desc;

-- История ошибок (все попытки)
select entity_id, error_text, created_at_utc
from sync_errors
order by created_at_utc desc
limit 50;
