# Сброс служебной БД перед демонстрацией для ВКР.
# Пример: .\scripts\demo-reset-db.ps1 -User sysync -Database sysync

param(
    [string]$User = "postgres",
    [string]$Database = "sysync",
    [string]$Host = "localhost",
    [int]$Port = 5432
)

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$sql = Join-Path $root "db\004_reset_sync_for_retest.sql"

Write-Host "Applying $sql to database $Database on ${Host}:${Port}..."
& psql -h $Host -p $Port -U $User -d $Database -f $sql
if ($LASTEXITCODE -ne 0) {
    Write-Error "psql failed. Adjust -User/-Database or run SQL manually in pgAdmin."
    exit 1
}
Write-Host "Done. sync_jobs, sync_entity_log, sync_checkpoints cleared."
