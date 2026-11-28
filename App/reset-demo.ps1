[CmdletBinding()]
param(
    [string]$SqlServerInstance = 'localhost'
)

$ErrorActionPreference = 'Stop'
$env:PATH = "$env:LocalAppData\Microsoft\dotnet;$env:USERPROFILE\.dotnet\tools;C:\Program Files\PostgreSQL\18\bin;$env:PATH"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = 1

if ([string]::IsNullOrWhiteSpace($env:BT_DEMO_PASSWORD)) {
    throw 'Debes definir $env:BT_DEMO_PASSWORD antes de ejecutar reset-demo.ps1.'
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$webProj = Join-Path $repoRoot 'App\BookTracker.Web'
$pgDdl = Join-Path $repoRoot 'FBD\scripts\postgresql\01_ddl_book_tracker_postgresql.sql'
$pgDml = Join-Path $repoRoot 'FBD\scripts\postgresql\02_dml_datos_muestra_postgresql.sql'
$ssDdl = Join-Path $repoRoot 'FBD\scripts\sqlserver\01_ddl_book_tracker_sqlserver.sql'
$ssDml = Join-Path $repoRoot 'FBD\scripts\sqlserver\02_dml_datos_muestra_sqlserver.sql'

Write-Host '=== 1/6 Recreando SQL Server 2022 (book_tracker) desde 01 DDL y 02 DML ==='
sqlcmd -S $SqlServerInstance -d master -E -C -b -Q "IF DB_ID(N'book_tracker') IS NOT NULL BEGIN ALTER DATABASE book_tracker SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE book_tracker; END"
if ($LASTEXITCODE -ne 0) { throw 'Fallo al limpiar book_tracker en SQL Server.' }
sqlcmd -S $SqlServerInstance -E -C -b -f 65001 -i $ssDdl | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Fallo 01_ddl en SQL Server.' }
sqlcmd -S $SqlServerInstance -d book_tracker -E -C -b -f 65001 -i $ssDml | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Fallo 02_dml en SQL Server.' }
Write-Host '[SQL Server 2022] DDL + DML aplicados correctamente.'

Write-Host '=== 2/6 Recreando PostgreSQL 18 (book_tracker) desde 01 DDL y 02 DML ==='
$secretsJson = dotnet user-secrets list --project $webProj --json 2>$null | Out-String
$pgConnMatch = ($secretsJson | Select-String -Pattern '"ConnectionStrings:Postgres"\s*:\s*"([^"]+)"')
if (-not $pgConnMatch) {
    throw 'No se encontro ConnectionStrings:Postgres en user-secrets de BookTracker.Web.'
}
$pgConn = $pgConnMatch.Matches[0].Groups[1].Value
$pgUser = if ($pgConn -match '(?:Username|User ID)=([^;]+)') { $Matches[1] } else { 'postgres' }
$pgHost = if ($pgConn -match 'Host=([^;]+)') { $Matches[1] } else { 'localhost' }
$pgPort = if ($pgConn -match 'Port=([^;]+)') { $Matches[1] } else { '5432' }
$pgDb   = if ($pgConn -match 'Database=([^;]+)') { $Matches[1] } else { 'book_tracker' }
if ($pgConn -match 'Password=([^;]+)') { $env:PGPASSWORD = $Matches[1] }

try {
    psql -w -U $pgUser -h $pgHost -p $pgPort -d $pgDb -v ON_ERROR_STOP=1 -c "DO `$`$ DECLARE r RECORD; BEGIN FOR r IN (SELECT tablename FROM pg_tables WHERE schemaname = 'public') LOOP EXECUTE 'DROP TABLE IF EXISTS public.' || quote_ident(r.tablename) || ' CASCADE'; END LOOP; END `$`$;" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Fallo al limpiar tablas en PostgreSQL.' }
    psql -w -U $pgUser -h $pgHost -p $pgPort -d $pgDb -v ON_ERROR_STOP=1 -f $pgDdl | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Fallo 01_ddl en PostgreSQL.' }
    psql -w -U $pgUser -h $pgHost -p $pgPort -d $pgDb -v ON_ERROR_STOP=1 -f $pgDml | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Fallo 02_dml en PostgreSQL.' }
    Write-Host '[PostgreSQL 18] DDL + DML aplicados correctamente.'
}
finally {
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
    $pgConn = $null; $secretsJson = $null
}

Write-Host '=== 3/6 Sembrando contrasenas demo (Argon2id desde BT_DEMO_PASSWORD) ==='
dotnet run --project $webProj -- seed-demo-passwords
if ($LASTEXITCODE -ne 0) { throw 'Fallo seed-demo-passwords.' }

Write-Host '=== 4/6 Aplicando matriz oficial RBAC y doble rol de gabriela_deleon ==='
dotnet run --no-build --project $webProj -- seed-rbac-permissions
if ($LASTEXITCODE -ne 0) { throw 'Fallo seed-rbac-permissions.' }

Write-Host '=== 5/6 Verificando logins demo en ambos motores ==='
dotnet run --no-build --project $webProj -- verify-demo-logins
if ($LASTEXITCODE -ne 0) { throw 'Fallo verify-demo-logins.' }

Write-Host '=== 6/6 Comparando conteo de las 100 tablas entre PostgreSQL 18 y SQL Server 2022 ==='
dotnet run --no-build --project $webProj -- verify-100-tables
if ($LASTEXITCODE -ne 0) { throw 'Fallo comparacion de paridad en las 100 tablas.' }

Write-Host '=== RESET DEMO COMPLETADO AL 100% (AMBOS MOTORES IDENTICOS) ==='
