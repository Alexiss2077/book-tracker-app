[CmdletBinding()]
param(
    # probar: compila, corre todas las pruebas, recrea las bases (reset-demo) y deja la app corriendo
    # publicar: commit y push de los cambios pendientes
    # reset: solo recrea las bases (reset-demo) y vuelve a iniciar la app
    # perf: prueba de volumen RNF-A-15 (100,000 libros en almacenamiento temporal; no toca las bases de la demo)
    # (probar recrea las bases antes de las pruebas para que corran sobre los datos de muestra recien cargados)
    [ValidateSet('probar', 'publicar', 'reset', 'app', 'perf')]
    [string]$Paso = 'probar',
    [string]$Mensaje = ''
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$appDir = Join-Path $repoRoot 'App'
$logDir = Join-Path $repoRoot '_claude_logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$log = Join-Path $logDir "$Paso.log"
Remove-Item $log -ErrorAction SilentlyContinue
Start-Transcript -Path $log -Force | Out-Null

$env:PATH = "$env:LocalAppData\Microsoft\dotnet;$env:USERPROFILE\.dotnet\tools;C:\Program Files\PostgreSQL\18\bin;$env:PATH"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = 1

# La transcripción de Windows PowerShell no guarda la salida de programas nativos: se reenvía con Write-Host
function Out-Log { process { Write-Host $_ } }

function Start-App {
    $webProj = Join-Path $appDir 'BookTracker.Web'
    Start-Process powershell -ArgumentList @('-NoExit', '-Command', "`$env:PATH='$env:PATH'; Set-Location '$appDir'; dotnet run --project BookTracker.Web --no-build") | Out-Null
    Write-Host 'APP: iniciada en una ventana aparte (localhost:5051).'
}

try {
    Set-Location $repoRoot
    Write-Host "=== Paso: $Paso  ($(Get-Date -Format s)) ==="

    if ($Paso -eq 'probar') {
        Write-Host '--- Deteniendo instancias de BookTracker.Web para liberar los archivos compilados ---'
        Get-Process -Name 'BookTracker.Web' -ErrorAction SilentlyContinue | Stop-Process -Force
        Start-Sleep -Seconds 2

        Write-Host '--- dotnet restore + build ---'
        dotnet restore (Join-Path $appDir 'BookTracker.sln') | Out-Log
        if ($LASTEXITCODE -ne 0) { throw 'RESTORE FALLO' }
        dotnet build (Join-Path $appDir 'BookTracker.sln') --no-restore -v minimal | Out-Log
        if ($LASTEXITCODE -ne 0) { throw 'BUILD FALLO' }

        Write-Host '--- reset-demo previo (las pruebas corren sobre los datos de muestra recien cargados) ---'
        if ([string]::IsNullOrWhiteSpace($env:BT_DEMO_PASSWORD)) { throw 'Falta BT_DEMO_PASSWORD' }
        & (Join-Path $appDir 'reset-demo.ps1') | Out-Log

        Write-Host '--- dotnet test (ambos motores) ---'
        dotnet test (Join-Path $appDir 'BookTracker.sln') --no-build -v minimal | Out-Log
        if ($LASTEXITCODE -ne 0) { throw 'PRUEBAS FALLARON' }

        Write-Host '--- Paquetes vulnerables ---'
        dotnet list (Join-Path $appDir 'BookTracker.sln') package --vulnerable --include-transitive | Out-Log

        Write-Host '--- reset-demo (bases limpias e identicas) ---'
        if ([string]::IsNullOrWhiteSpace($env:BT_DEMO_PASSWORD)) { throw 'Falta BT_DEMO_PASSWORD' }
        & (Join-Path $appDir 'reset-demo.ps1') | Out-Log

        Start-App
    }
    elseif ($Paso -eq 'reset') {
        Get-Process -Name 'BookTracker.Web' -ErrorAction SilentlyContinue | Stop-Process -Force
        Start-Sleep -Seconds 2
        if ([string]::IsNullOrWhiteSpace($env:BT_DEMO_PASSWORD)) { throw 'Falta BT_DEMO_PASSWORD' }
        & (Join-Path $appDir 'reset-demo.ps1') | Out-Log
        Start-App
    }
    elseif ($Paso -eq 'perf') {
        Get-Process -Name 'BookTracker.Web' -ErrorAction SilentlyContinue | Stop-Process -Force
        Start-Sleep -Seconds 2
        dotnet build (Join-Path $appDir 'BookTracker.Web') -v minimal | Out-Log
        if ($LASTEXITCODE -ne 0) { throw 'BUILD FALLO' }
        Write-Host '--- Prueba de volumen RNF-A-15 (almacenamiento temporal) ---'
        dotnet run --no-build --project (Join-Path $appDir 'BookTracker.Web') -- perf-catalog-volume 100000 | Out-Log
        $perfExit = $LASTEXITCODE
        Start-App
        if ($perfExit -ne 0) { throw 'PRUEBA DE VOLUMEN NO CUMPLE O FALLO' }
    }
    elseif ($Paso -eq 'app') {
        Start-App
    }
    elseif ($Paso -eq 'publicar') {
        git status --short | Out-Log
        git add -A
        Write-Host '--- Revision de secretos en lo que se va a subir ---'
        # Los marcadores de ejemplo entre < > (p. ej. Password=<PASSWORD_PG> del manual) no cuentan como secretos
        $hits = git diff --cached -U0 -- . ':(exclude)App/tools/verificar-y-publicar.ps1' | Select-String -Pattern '(Password=[^;()\[\s"''$<]{3,}|PGPASSWORD=[^;()\[\s"''$<]{3,}|BT_DEMO_PASSWORD\s*=\s*["''][^"''<]+|TotpKey"\s*:\s*"|-----BEGIN)'
        if ($hits) { $hits | ForEach-Object { Write-Host "POSIBLE SECRETO: $_" }; throw 'Se detectaron posibles secretos; no se hizo commit.' }
        if ([string]::IsNullOrWhiteSpace($Mensaje)) { $Mensaje = 'Cambios de verificacion final' }
        $body = "$Mensaje`n`nCo-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`nClaude-Session: https://claude.ai/code/session_01AvNaHRdvRjg8SRuorJyzoU"
        git commit -m $body
        if ($LASTEXITCODE -ne 0) { throw 'COMMIT FALLO' }
        git push origin main
        if ($LASTEXITCODE -ne 0) { throw 'PUSH FALLO' }
        git log --oneline -3 | Out-Log
    }

    Write-Host "=== RESULTADO: OK ($Paso) ==="
}
catch {
    Write-Host "=== RESULTADO: ERROR ($Paso): $($_.Exception.Message) ==="
}
finally {
    Remove-Item Env:\BT_DEMO_PASSWORD -ErrorAction SilentlyContinue
    Stop-Transcript | Out-Null
}
