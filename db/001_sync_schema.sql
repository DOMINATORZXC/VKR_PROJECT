-- Technical tables for synchronization control.
create table if not exists sync_jobs (
    id bigserial primary key,
    started_at_utc timestamp not null default now(),
    finished_at_utc timestamp null,
    status varchar(32) not null,
    message text null
);

create table if not exists sync_checkpoints (
    id bigserial primary key,
    source_name varchar(100) not null unique,
    last_updated_at_utc timestamp not null,
    updated_at_utc timestamp not null default now()
);

create table if not exists sync_errors (
    id bigserial primary key,
    source_name varchar(100) not null,
    entity_type varchar(100) not null,
    entity_id varchar(100) not null,
    error_text text not null,
    created_at_utc timestamp not null default now()
);

create table if not exists id_mappings (
    id bigserial primary key,
    source_name varchar(100) not null,
    source_entity_id varchar(100) not null,
    target_name varchar(100) not null,
    target_entity_id varchar(100) not null,
    created_at_utc timestamp not null default now(),
    unique (source_name, source_entity_id, target_name)
);

-- Журнал операций: текущий статус синхронизации по каждой записи.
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
