-- Сброс служебных таблиц перед повторным экспериментом.
-- psql -U sysync -d sysync -f db/004_reset_sync_for_retest.sql

truncate table sync_errors restart identity cascade;
truncate table sync_entity_log restart identity cascade;
truncate table id_mappings restart identity cascade;
truncate table sync_jobs restart identity cascade;
delete from sync_checkpoints where source_name = 'legacy-orders';
