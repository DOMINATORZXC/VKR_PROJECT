-- Миграция для существующих установок: журнал статусов синхронизации по записям.
-- psql -U sysync -d sysync -f db/005_sync_entity_log.sql

create table if not exists sync_entity_log (
    id bigserial primary key,
    job_id bigint null,
    source_name varchar(100) not null,
    entity_type varchar(100) not null,
    entity_id varchar(100) not null,
    sync_status varchar(32) not null,
    details text null,
    created_at_utc timestamp not null default now(),
    updated_at_utc timestamp not null default now(),
    unique (source_name, entity_type, entity_id),
    check (sync_status in ('pending', 'synced', 'failed'))
);

create index if not exists ix_sync_entity_log_status on sync_entity_log (sync_status);
create index if not exists ix_sync_entity_log_updated on sync_entity_log (updated_at_utc desc);
