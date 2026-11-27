[CmdletBinding()]
param(
    [string]$ModelsDir = '',
    [string]$ContextPath = '',
    [switch]$VerifyParity
)

$ErrorActionPreference = 'Stop'

$appRoot = Split-Path -Parent $PSScriptRoot
$webDir = Join-Path $appRoot 'BookTracker.Web'

if ([string]::IsNullOrWhiteSpace($ModelsDir)) {
    $ModelsDir = Join-Path $webDir 'Models'
}
if ([string]::IsNullOrWhiteSpace($ContextPath)) {
    $ContextPath = Join-Path $webDir 'Data\BookTrackerContext.cs'
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Invoke-PostProcessContext([string]$Path) {
    if (-not (Test-Path $Path)) {
        throw "No se encontro el DbContext en: $Path"
    }

    $content = [System.IO.File]::ReadAllText($Path, $utf8NoBom)
    $normalized = $content -replace "`r`n", "`n"

    # 1. Quitar extensiones especificas de Postgres y anotaciones de motor
    $normalized = [regex]::Replace($normalized, '(?m)^[ \t]*modelBuilder\.HasPostgresExtension\([^;]*\);\n?', '')
    $normalized = [regex]::Replace($normalized, '(?m)^[ \t]*modelBuilder\.HasAnnotation\("Npgsql:[^;]*\);\n?', '')

    # 2. Quitar HasColumnType, HasDefaultValueSql y anotaciones de identidad especificas de un motor
    $normalized = [regex]::Replace($normalized, '(?m)^[ \t]*entity\.Property\([^\n;]+\)\.(?:UseIdentityAlwaysColumn|UseIdentityByDefaultColumn|UseSerialColumn|UseIdentityColumn)\(\);\n?', '')
    $normalized = [regex]::Replace($normalized, '(?m)^[ \t]*entity\.Property\([^\n;]+\)\.(?:HasDefaultValueSql|HasColumnType)\([^\n;]+\);\n?', '')
    $normalized = [regex]::Replace($normalized, '\.(?:UseIdentityAlwaysColumn|UseIdentityByDefaultColumn|UseSerialColumn|UseIdentityColumn)\(\)', '')
    $normalized = [regex]::Replace($normalized, '\.(?:HasDefaultValueSql|HasColumnType)\([^()]*(?:\([^()]*\)[^()]*)*\)', '')

    # 3. Quitar las 300 FK de auditoria (creado_por, modificado_por, eliminado_por) de OnModelCreating
    $normalized = [regex]::Replace(
        $normalized,
        '(?ms)^[ \t]*entity\.HasOne\(d => d\.(?:CreadoPorNavigation|ModificadoPorNavigation|EliminadoPorNavigation)\)\.[^;]+;\n?',
        ''
    )

    # 4. Limpiar saltos de linea redundantes dentro de bloques entity => { ... }
    $normalized = [regex]::Replace($normalized, '(\n[ \t]*entity\.HasKey[^\n]+\n)\n+(?=[ \t]*\})', '$1')
    $normalized = [regex]::Replace($normalized, '\n{3,}', "`n`n")
    $normalized = [regex]::Replace($normalized, '\n\n([ \t]*\}\);)', "`n`$1")

    $finalText = ($normalized -replace "`n", "`r`n").TrimEnd() + "`r`n"
    if ($finalText -ne $content) {
        [System.IO.File]::WriteAllText($Path, $finalText, $utf8NoBom)
    }
}

function Invoke-PostProcessModels([string]$Dir) {
    if (-not (Test-Path $Dir)) {
        throw "No se encontro el directorio Models en: $Dir"
    }

    $files = Get-ChildItem -Path $Dir -Filter '*.cs' | Where-Object { $_.Name -ne 'ErrorViewModel.cs' }
    foreach ($file in $files) {
        $content = [System.IO.File]::ReadAllText($file.FullName, $utf8NoBom)
        $normalized = $content -replace "`r`n", "`n"

        # 1. Quitar atributos especificos de motor y convertir TypeName decimal a [Precision(p, s)] neutral
        $normalized = [regex]::Replace($normalized, '(?m)^[ \t]*\[Unicode\([^\]]*\)\]\n', '')
        $normalized = [regex]::Replace(
            $normalized,
            '([ \t]*)\[Column\("([^"]+)",\s*TypeName\s*=\s*"decimal\((\d+),\s*(\d+)\)"\)\]',
            '$1[Column("$2")]' + "`n" + '$1[Precision($3, $4)]'
        )
        $normalized = [regex]::Replace($normalized, '(\[Column\("[^"]+")\s*,\s*TypeName\s*=\s*"[^"]+"(\)\])', '$1$2')

        # 2. Normalizar [Precision(0, 0)] en TimeOnly a [Precision(0)] y quitar [Precision(0)] en DateTime (especifico de datetime2(0))
        $normalized = [regex]::Replace(
            $normalized,
            '\[Precision\(0,\s*0\)\](\s*\n[ \t]*public\s+TimeOnly\??\s+)',
            '[Precision(0)]$1'
        )
        $normalized = [regex]::Replace(
            $normalized,
            '(?m)^[ \t]*\[Precision\(0\)\]\n(?=[ \t]*public\s+DateTime\??\s+)',
            ''
        )

        # 3. Eliminar propiedades de navegacion de las 300 FK de auditoria
        $normalized = [regex]::Replace(
            $normalized,
            '(?ms)^[ \t]*\[ForeignKey\("(?:CreadoPor|ModificadoPor|EliminadoPor)"\)\]\n[ \t]*\[InverseProperty\("[^"]+"\)\]\n[ \t]*public virtual Usuario\?? (?:CreadoPorNavigation|ModificadoPorNavigation|EliminadoPorNavigation) \{ get; set; \}(?: = null!;)?\n?',
            ''
        )

        # 4. Eliminar las 300 colecciones inversas de auditoria en Usuario
        if ($file.BaseName -eq 'Usuario') {
            $normalized = [regex]::Replace(
                $normalized,
                '(?ms)^[ \t]*\[InverseProperty\("(?:CreadoPorNavigation|ModificadoPorNavigation|EliminadoPorNavigation)"\)\]\n[ \t]*public virtual ICollection<[^>]+> \w+ \{ get; set; \} = new List<[^>]+>\(\);\n?',
                ''
            )
        }

        # 5. Limpiar lineas en blanco redundantes
        $normalized = [regex]::Replace($normalized, '\n{3,}', "`n`n")
        $normalized = [regex]::Replace($normalized, '\n+(\}\s*)$', "`n`$1")

        $finalText = ($normalized -replace "`n", "`r`n").TrimEnd() + "`r`n"
        if ($finalText -ne $content) {
            [System.IO.File]::WriteAllText($file.FullName, $finalText, $utf8NoBom)
        }
    }

    return $files.Count
}

function Get-ModelSignatureMap([string]$Dir) {
    $map = @{}
    $files = Get-ChildItem -Path $Dir -Filter '*.cs' | Where-Object { $_.Name -ne 'ErrorViewModel.cs' } | Sort-Object Name
    foreach ($file in $files) {
        $text = ([System.IO.File]::ReadAllText($file.FullName, $utf8NoBom)) -replace "`r`n", "`n"
        $classMatch = [regex]::Match($text, 'public partial class (\w+)')
        if (-not $classMatch.Success) { continue }
        $className = $classMatch.Groups[1].Value

        $props = @()
        $propMatches = [regex]::Matches(
            $text,
            '(?ms)((?:^[ \t]*\[[^\]]+\]\n)*)^[ \t]*public\s+(?:virtual\s+)?([^\s\{]+)\s+(\w+)\s*\{\s*get;\s*set;\s*\}'
        )
        foreach ($pm in $propMatches) {
            $attrsBlock = $pm.Groups[1].Value
            $clrType = $pm.Groups[2].Value
            $propName = $pm.Groups[3].Value

            $strLen = ''
            $slMatch = [regex]::Match($attrsBlock, '\[StringLength\((\d+)\)\]')
            if ($slMatch.Success) { $strLen = $slMatch.Groups[1].Value }

            $prec = ''
            $prMatch = [regex]::Match($attrsBlock, '\[Precision\(([^\)]+)\)\]')
            if ($prMatch.Success) { $prec = ($prMatch.Groups[1].Value -replace '\s+', '') }

            $col = ''
            $colMatch = [regex]::Match($attrsBlock, '\[Column\("([^"]+)"\)\]')
            if ($colMatch.Success) { $col = $colMatch.Groups[1].Value }

            $props += "$propName|$clrType|$col|$strLen|$prec"
        }

        $map[$className] = ($props -join ';')
    }
    return $map
}

function Test-EngineParity([string]$PrimaryModelsDir, [string]$PrimaryContextPath) {
    $tmpDir = Join-Path $appRoot '.tmp_sqlserver_scaffold'
    $tmpModels = Join-Path $tmpDir 'Models'
    $tmpContextDir = Join-Path $tmpDir 'Data'
    $tmpContext = Join-Path $tmpContextDir 'BookTrackerSqlContext.cs'

    if (Test-Path $tmpDir) {
        Remove-Item -Recurse -Force $tmpDir
    }

    Write-Output "Generando scaffold temporal desde SQL Server para prueba de paridad..."
    Push-Location $webDir
    try {
        & dotnet ef dbcontext scaffold Name=ConnectionStrings:SqlServer Microsoft.EntityFrameworkCore.SqlServer `
            --context BookTrackerSqlContext `
            --context-dir ..\.tmp_sqlserver_scaffold\Data `
            --output-dir ..\.tmp_sqlserver_scaffold\Models `
            --data-annotations --no-onconfiguring --no-pluralize --force
        if ($LASTEXITCODE -ne 0) {
            throw "Fallo dotnet ef dbcontext scaffold para SQL Server."
        }
    }
    finally {
        Pop-Location
    }

    Invoke-PostProcessContext $tmpContext
    $ssCount = Invoke-PostProcessModels $tmpModels

    $pgMap = Get-ModelSignatureMap $PrimaryModelsDir
    $ssMap = Get-ModelSignatureMap $tmpModels

    $diffs = @()
    $allClasses = ($pgMap.Keys + $ssMap.Keys) | Sort-Object -Unique
    foreach ($cls in $allClasses) {
        if (-not $pgMap.ContainsKey($cls)) { $diffs += "Falta clase en Postgres: $cls"; continue }
        if (-not $ssMap.ContainsKey($cls)) { $diffs += "Falta clase en SQL Server: $cls"; continue }
        if ($pgMap[$cls] -ne $ssMap[$cls]) {
            $diffs += "Diferencia en clase $cls`n  PG: $($pgMap[$cls])`n  SS: $($ssMap[$cls])"
        }
    }

    if ($diffs.Count -gt 0) {
        throw "Fallo paridad entre motores:`n$($diffs -join "`n")"
    }

    Remove-Item -Recurse -Force $tmpDir
    Write-Output "PARIDAD DE MODELOS VERIFICADA: $($pgMap.Count) clases PG == $ssCount clases SQL Server (0 diferencias en clases, propiedades, tipos CLR y longitudes)."
}

Invoke-PostProcessContext $ContextPath
$count = Invoke-PostProcessModels $ModelsDir
Write-Output "Post-proceso aplicado sobre $count modelos en $ModelsDir y DbContext en $ContextPath."

if ($VerifyParity) {
    Test-EngineParity -PrimaryModelsDir $ModelsDir -PrimaryContextPath $ContextPath
}
