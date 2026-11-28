[CmdletBinding()]
param(
    # probar: compila, corre todas las pruebas, recrea las bases (reset-demo) y deja la app corriendo
    # publicar: commit y push de los cambios pendientes
    # reset: solo recrea las bases (reset-demo) y vuelve a iniciar la app
    [ValidateSet('probar', 'publicar', 'reset', 'app')]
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
        dotnet restore (Join-Path $appDir 'BookTracker.sln')
        if ($LASTEXITCODE -ne 0) { throw 'RESTORE FALLO' }
        dotnet build (Join-Path $appDir 'BookTracker.sln') --no-restore -v minimal
        if ($LASTEXITCODE -ne 0) { throw 'BUILD FALLO' }

        Write-Host '--- dotnet test (ambos motores) ---'
        dotnet test (Join-Path $appDir 'BookTracker.sln') --no-build -v minimal
        if ($LASTEXITCODE -ne 0) { throw 'PRUEBAS FALLARON' }

        Write-Host '--- Paquetes vulnerables ---'
        dotnet list (Join-Path $appDir 'BookTracker.sln') package --vulnerable --include-transitive

        Write-Host '--- reset-demo (bases limpias e identicas) ---'
        if ([string]::IsNullOrWhiteSpace($env:BT_DEMO_PASSWORD)) { throw 'Falta BT_DEMO_PASSWORD' }
        & (Join-Path $appDir 'reset-demo.ps1')

        Start-App
    }
    elseif ($Paso -eq 'reset') {
        Get-Process -Name 'BookTracker.Web' -ErrorAction SilentlyContinue | Stop-Process -Force
        Start-Sleep -Seconds 2
        if ([string]::IsNullOrWhiteSpace($env:BT_DEMO_PASSWORD)) { throw 'Falta BT_DEMO_PASSWORD' }
        & (Join-Path $appDir 'reset-demo.ps1')
        Start-App
    }
    elseif ($Paso -eq 'app') {
        Start-App
    }
    elseif ($Paso -eq 'publicar') {
        git status --short
        git add -A
        Write-Host '--- Revision de secretos en lo que se va a subir ---'
        $hits = git diff --cached -U0 -- . ':(exclude)App/tools/verificar-y-publicar.ps1' | Select-String -Pattern '(Password=|PGPASSWORD=|BT_DEMO_PASSWORD\s*=\s*["''][^"'']+|TotpKey"\s*:\s*"|-----BEGIN)'
        if ($hits) { $hits | ForEach-Object { Write-Host "POSIBLE SECRETO: $_" }; throw 'Se detectaron posibles secretos; no se hizo commit.' }
        if ([string]::IsNullOrWhiteSpace($Mensaje)) { $Mensaje = 'Cambios de verificacion final' }
        $body = "$Mensaje`n`nCo-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`nClaude-Session: https://claude.ai/code/session_01AvNaHVLZzmqhQfaJHppNZB"
        git commit -m $body
        if ($LASTEXITCODE -ne 0) { throw 'COMMIT FALLO' }
        git push origin main
        if ($LASTEXITCODE -ne 0) { throw 'PUSH FALLO' }
        git log --oneline -3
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
