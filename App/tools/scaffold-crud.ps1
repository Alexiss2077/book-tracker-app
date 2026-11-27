[CmdletBinding()]
param(
    [int]$MaxParallel = 6,
    [switch]$ForceScaffold,
    [switch]$PatchOnly
)

$ErrorActionPreference = 'Stop'

$appRoot = Split-Path -Parent $PSScriptRoot
$webDir = Join-Path $appRoot 'BookTracker.Web'
$modelsDir = Join-Path $webDir 'Models'
$controllersDir = Join-Path $webDir 'Controllers\Admin'
$viewsDir = Join-Path $webDir 'Views'
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

New-Item -ItemType Directory -Force -Path $controllersDir | Out-Null

# Submódulo -> Permiso requerido (según tabla permiso sembrada en FBD)
$submodulePermissions = @{
    'A1' = 'SEC_GESTION_USUARIOS'
    'A2' = 'SEC_GESTION_USUARIOS'
    'A3' = 'SEC_GESTION_SESIONES'
    'A4' = 'SEC_GESTION_SESIONES'
    'A5' = 'ARCO_RESOLVER'
    'A6' = 'CAT_CREAR_LIBRO'
    'A7' = 'BIB_GESTION_PROPIA'
    'A8' = 'BIB_GESTION_COPIAS'
    'A9' = 'BIB_IMPORTAR_CSV'
    'B1' = 'LEC_REGISTRAR_SESION'
    'B2' = 'LEC_GESTION_NOTAS'
    'B3' = 'COM_PUBLICAR_RESENA'
    'B4' = 'HAB_GESTION_METAS'
    'B5' = 'HAB_GESTION_METAS'
    'B6' = 'GAM_VER_LOGROS'
    'B7' = 'AUD_CONSULTAR_BITACORA'
    'B8' = 'CLU_MODERAR_FORO'
    'B9' = 'AUD_CONSULTAR_BITACORA'
}

# Tabla snake_case -> Submódulo A1..A9 / B1..B9
$tableSubmodules = @{
    'usuario' = 'A1'; 'perfil_usuario' = 'A1'; 'credencial_usuario' = 'A1'; 'historial_credencial' = 'A1'; 'politica_contrasena' = 'A1'
    'rol' = 'A2'; 'permiso' = 'A2'; 'rol_permiso' = 'A2'; 'usuario_rol' = 'A2'
    'sesion_usuario' = 'A3'; 'bitacora_acceso' = 'A3'; 'bloqueo_cuenta' = 'A3'; 'token_recuperacion' = 'A3'
    'metodo_2fa' = 'A4'; 'codigo_respaldo_2fa' = 'A4'; 'dispositivo_usuario' = 'A4'
    'idioma' = 'A5'; 'preferencia_usuario' = 'A5'; 'version_aviso_privacidad' = 'A5'; 'consentimiento_privacidad' = 'A5'; 'tipo_solicitud_arco' = 'A5'; 'solicitud_arco' = 'A5'
    'autor' = 'A6'; 'editorial' = 'A6'; 'libro' = 'A6'; 'tipo_colaborador' = 'A6'; 'libro_autor' = 'A6'; 'formato_libro' = 'A6'; 'edicion' = 'A6'; 'genero' = 'A6'; 'libro_genero' = 'A6'; 'serie_libro' = 'A6'; 'libro_serie' = 'A6'
    'estado_lectura' = 'A7'; 'ejemplar_usuario' = 'A7'; 'etiqueta' = 'A7'; 'etiqueta_ejemplar' = 'A7'; 'estante' = 'A7'; 'estante_ejemplar' = 'A7'; 'coleccion' = 'A7'; 'coleccion_ejemplar' = 'A7'
    'ubicacion_fisica' = 'A8'; 'copia_fisica' = 'A8'; 'fuente_adquisicion' = 'A8'; 'suscripcion_lectura' = 'A8'; 'archivo_digital' = 'A8'; 'wishlist_item' = 'A8'; 'adquisicion' = 'A8'
    'importacion_biblioteca' = 'A9'; 'detalle_importacion' = 'A9'
    'ciclo_lectura' = 'B1'; 'lugar_lectura' = 'B1'; 'sesion_lectura' = 'B1'; 'pausa_sesion_lectura' = 'B1'; 'progreso_lectura' = 'B1'
    'tipo_nota' = 'B2'; 'nota' = 'B2'; 'cita' = 'B2'; 'nota_etiqueta' = 'B2'; 'adjunto_nota' = 'B2'
    'resena' = 'B3'; 'calificacion' = 'B3'; 'criterio_calificacion' = 'B3'; 'calificacion_criterio' = 'B3'; 'resena_reaccion' = 'B3'; 'resena_comentario' = 'B3'
    'tipo_meta' = 'B4'; 'meta_lectura' = 'B4'; 'progreso_meta' = 'B4'; 'habito_lectura' = 'B4'; 'habito_programacion' = 'B4'; 'registro_habito' = 'B4'; 'racha_lectura' = 'B4'
    'canal_notificacion' = 'B5'; 'tipo_evento_notificacion' = 'B5'; 'recordatorio' = 'B5'; 'preferencia_notificacion' = 'B5'; 'notificacion' = 'B5'
    'logro' = 'B6'; 'logro_usuario' = 'B6'; 'nivel_lector' = 'B6'; 'movimiento_puntos' = 'B6'
    'estadistica_diaria' = 'B7'; 'estadistica_mensual' = 'B7'; 'reporte_generado' = 'B7'
    'club_lectura' = 'B8'; 'rol_club' = 'B8'; 'miembro_club' = 'B8'; 'libro_club' = 'B8'; 'reunion_club' = 'B8'; 'asistencia_reunion' = 'B8'; 'mensaje_club' = 'B8'; 'seguimiento_usuario' = 'B8'; 'reto_lectura' = 'B8'; 'participante_reto' = 'B8'; 'recomendacion_libro' = 'B8'
    'auditoria_transaccion' = 'B9'; 'auditoria_detalle_cambio' = 'B9'; 'sincronizacion_dispositivo' = 'B9'; 'exportacion_datos' = 'B9'
}

$secretTables = [System.Collections.Generic.HashSet[string]]::new([string[]]@(
    'credencial_usuario',
    'historial_credencial',
    'sesion_usuario',
    'metodo_2fa',
    'codigo_respaldo_2fa',
    'token_recuperacion',
    'dispositivo_usuario'
), [System.StringComparer]::OrdinalIgnoreCase)

$secretProperties = @('HashContrasena', 'HashAnterior', 'HashToken', 'SecretoCifrado', 'HashCodigo', 'HuellaDispositivo')
$auditFields = @('CreadoPor', 'FechaCreacion', 'ModificadoPor', 'FechaModificacion', 'EliminadoPor', 'FechaEliminacion', 'Estatus')

# Analizar los 100 modelos para obtener PK, propiedad descriptiva (no secreta) y submódulo
$entities = @()
$pkToDisplay = @{}
$modelFiles = Get-ChildItem -Path $modelsDir -Filter '*.cs' | Where-Object { $_.Name -ne 'ErrorViewModel.cs' } | Sort-Object Name

foreach ($mf in $modelFiles) {
    $src = [System.IO.File]::ReadAllText($mf.FullName, $utf8NoBom)
    $tblMatch = [regex]::Match($src, '\[Table\("([^"]+)"\)\]')
    if (-not $tblMatch.Success) { continue }
    $tableName = $tblMatch.Groups[1].Value
    $className = $mf.BaseName
    $sub = $tableSubmodules[$tableName]
    $perm = if ($tableName -eq 'bloqueo_cuenta') { 'SEC_DESBLOQUEO_CUENTA' } else { $submodulePermissions[$sub] }

    $propMatches = [regex]::Matches($src, 'public\s+(?!virtual\s+)([\w\?]+)\s+(\w+)\s*\{\s*get;\s*set;\s*\}')
    $scalarProps = @()
    foreach ($pm in $propMatches) {
        $scalarProps += [pscustomobject]@{ Type = $pm.Groups[1].Value; Name = $pm.Groups[2].Value }
    }

    $pkProp = $scalarProps[0].Name
    $strCandidates = $scalarProps | Where-Object {
        $_.Type -like 'string*' -and
        $_.Name -notin @('Estatus', 'Descripcion') -and
        $_.Name -notin $secretProperties
    } | Select-Object -ExpandProperty Name

    $displayProp = $null
    foreach ($prefix in @('Nombre', 'Titulo', 'Codigo', 'Correo', 'Folio', 'Isbn13', 'Isbn', 'NumeroVersion', 'Texto', 'Tipo', 'Canal', 'Criterio', 'Formato', 'Nivel', 'Rol', 'Permiso', 'Idioma', 'IpOrigen')) {
        $hit = $strCandidates | Where-Object { $_ -like "$prefix*" } | Select-Object -First 1
        if ($hit) { $displayProp = $hit; break }
    }
    if (-not $displayProp) {
        $displayProp = $strCandidates | Select-Object -First 1
    }
    if (-not $displayProp) {
        $hasDesc = $scalarProps | Where-Object { $_.Name -eq 'Descripcion' }
        $displayProp = if ($hasDesc) { 'Descripcion' } else { $pkProp }
    }

    $pkToDisplay[$pkProp] = $displayProp
    $entities += [pscustomobject]@{
        ClassName  = $className
        TableName  = $tableName
        Submodule  = $sub
        Permission = $perm
        IsSecret   = $secretTables.Contains($tableName)
        PkProp     = $pkProp
        Display    = $displayProp
    }
}

Write-Output "Entidades detectadas: $($entities.Count)"

if (-not $PatchOnly) {
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = 1

    Write-Output "Compilando BookTracker.Web antes de ejecutar dotnet-aspnet-codegenerator..."
    Push-Location $webDir
    try {
        & dotnet build
        if ($LASTEXITCODE -ne 0) { throw "Error compilando BookTracker.Web" }
    }
    finally {
        Pop-Location
    }

    $toScaffold = $entities | Where-Object {
        $ctrlPath = Join-Path $controllersDir "$($_.ClassName)Controller.cs"
        $idxPath = Join-Path $viewsDir "$($_.ClassName)\Index.cshtml"
        $ForceScaffold -or -not ((Test-Path $ctrlPath) -and (Test-Path $idxPath))
    }

    Write-Output "Ejecutando dotnet-aspnet-codegenerator para $($toScaffold.Count) entidades (MaxParallel=$MaxParallel)..."
    $queue = [System.Collections.Queue]::new()
    foreach ($item in $toScaffold) { $queue.Enqueue($item) }

    $running = @()
    $doneCount = 0
    $totalToRun = $toScaffold.Count

    while ($queue.Count -gt 0 -or $running.Count -gt 0) {
        while ($queue.Count -gt 0 -and $running.Count -lt $MaxParallel) {
            $ent = $queue.Dequeue()
            $job = Start-Job -ScriptBlock {
                param($dir, $cls, $pathEnv)
                $env:PATH = $pathEnv
                $env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
                $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = 1
                Set-Location $dir
                $out = & dotnet-aspnet-codegenerator controller `
                    -name "${cls}Controller" `
                    -m $cls `
                    -dc BookTrackerContext `
                    --relativeFolderPath Controllers/Admin `
                    --useDefaultLayout `
                    --referenceScriptLibraries `
                    --no-build `
                    --force 2>&1
                if ($LASTEXITCODE -ne 0) {
                    throw "Error en ${cls}:`n$($out -join "`n")"
                }
                return $cls
            } -ArgumentList $webDir, $ent.ClassName, $env:PATH
            $running += $job
        }

        if ($running.Count -gt 0) {
            $finished = Wait-Job -Job $running -Any
            foreach ($fj in @($running | Where-Object { $_.State -ne 'Running' })) {
                $clsDone = Receive-Job -Job $fj
                if ($fj.State -eq 'Failed') {
                    throw "Fallo scaffolding en job: $($fj.ChildJobs[0].JobStateInfo.Reason)"
                }
                Remove-Job -Job $fj
                $doneCount++
                Write-Output "  [$doneCount/$totalToRun] Scaffold completado: $clsDone"
            }
            $running = @($running | Where-Object { $_.State -eq 'Running' })
        }
    }
}

# --- PARCHES AUTOMATICOS POSTERIORES (IDEMPOTENTES) ---
Write-Output "Aplicando parches automaticos de seguridad, paginacion, auditoria, FK descriptivas y autorizacion..."

foreach ($ent in $entities) {
    $cls = $ent.ClassName
    $pk = $ent.PkProp
    $ctrlPath = Join-Path $controllersDir "${cls}Controller.cs"
    $entViewsDir = Join-Path $viewsDir $cls

    if (-not (Test-Path $ctrlPath)) {
        throw "Falta controlador: $ctrlPath"
    }

    # 1. Parchear Controlador
    $ctrlText = ([System.IO.File]::ReadAllText($ctrlPath, $utf8NoBom)) -replace "`r`n", "`n"

    # 1a. Agregar using Microsoft.AspNetCore.Authorization y atributo [Authorize(Policy = "...")]
    if ($ctrlText -notmatch 'using Microsoft\.AspNetCore\.Authorization;') {
        $ctrlText = $ctrlText -replace '(using Microsoft\.AspNetCore\.Mvc;\n)', "`$1using Microsoft.AspNetCore.Authorization;`n"
    }
    $authAttr = "[Authorize(Policy = `"Permiso:$($ent.Permission)`")]"
    if ($ctrlText -match '\[Authorize\(Policy = "Permiso:[^"]+"\)\]') {
        $ctrlText = [regex]::Replace($ctrlText, '\[Authorize\(Policy = "Permiso:[^"]+"\)\]', $authAttr)
    }
    else {
        $ctrlText = [regex]::Replace($ctrlText, '([ \t]*)(public class ' + $cls + 'Controller\b)', "`$1$authAttr`n`$1`$2")
    }

    # 1b. Quitar campos de auditoria de [Bind(...)] y agregar ModelState.Remove("Estatus")
    $ctrlText = [regex]::Replace($ctrlText, '\[Bind\("([^"]+)"\)\]', {
        param($m)
        $cols = $m.Groups[1].Value -split ',' | Where-Object { $_ -notin $auditFields }
        "[Bind(`"$($cols -join ',')`")]"
    })

    if ($ctrlText -notmatch 'ModelState\.Remove\("Estatus"\);') {
        $ctrlText = [regex]::Replace(
            $ctrlText,
            '(\n[ \t]*if \(ModelState\.IsValid\))',
            "`n            ModelState.Remove(`"Estatus`");`$1"
        )
    }

    # 1c. Paginacion con Skip y Take en Index (soporta entidades con y sin Include)
    if ($ctrlText -notmatch 'public async Task<IActionResult> Index\(int page = 1, int pageSize = 20\)') {
        $ctrlText = [regex]::Replace(
            $ctrlText,
            '(?s)public async Task<IActionResult> Index\(\)\s*\{\s*(?:var [^=]+=\s*([^;]+);\s*return View\(await [^\n;]+?\);|return View\(await ([^;]+?)\.ToListAsync\(\)\);)\s*\}',
            {
                param($m)
                $queryExpr = if ($m.Groups[1].Success -and -not [string]::IsNullOrWhiteSpace($m.Groups[1].Value)) {
                    $m.Groups[1].Value.Trim()
                }
                else {
                    $m.Groups[2].Value.Trim()
                }
                if ($queryExpr -match '\.ToListAsync\(\)$') {
                    $queryExpr = "_context.$cls"
                }
                @"
public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = $queryExpr;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.$pk)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }
"@
            }
        )
    }

    # 1d. SelectList descriptivos en lugar del Id
    $ctrlText = [regex]::Replace($ctrlText, 'new SelectList\(_context\.([A-Za-z0-9_]+),\s*"([A-Za-z0-9_]+)",\s*"([A-Za-z0-9_]+)"', {
        param($m)
        $dbSet = $m.Groups[1].Value
        $valField = $m.Groups[2].Value
        $dispField = if ($pkToDisplay.ContainsKey($valField)) { $pkToDisplay[$valField] } else { $m.Groups[3].Value }
        "new SelectList(_context.$dbSet, `"$valField`", `"$dispField`""
    })

    # 1e. Entidades con secretos: solo Index y Details (sin Create, Edit ni Delete)
    if ($ent.IsSecret) {
        $ctrlText = [regex]::Replace($ctrlText, '(?s)\n[ \t]*// GET: [^\n]+/Create.*?\n[ \t]*private bool ' + $cls + 'Exists\([^\)]+\)\s*\{.*?\n[ \t]*\}', '')
        $ctrlText = [regex]::Replace($ctrlText, '\n{3,}', "`n`n")
    }

    [System.IO.File]::WriteAllText($ctrlPath, ($ctrlText -replace "`n", "`r`n").TrimEnd() + "`r`n", $utf8NoBom)

    # 2. Parchear Vistas de la entidad
    if ($ent.IsSecret) {
        foreach ($vName in @('Create.cshtml', 'Edit.cshtml', 'Delete.cshtml')) {
            $vp = Join-Path $entViewsDir $vName
            if (Test-Path $vp) { Remove-Item -Force $vp }
        }
    }

    # 2a. Create.cshtml y Edit.cshtml (quitar campos de auditoria)
    foreach ($vName in @('Create.cshtml', 'Edit.cshtml')) {
        $vp = Join-Path $entViewsDir $vName
        if (-not (Test-Path $vp)) { continue }
        $vt = ([System.IO.File]::ReadAllText($vp, $utf8NoBom)) -replace "`r`n", "`n"
        foreach ($af in $auditFields) {
            $vt = [regex]::Replace($vt, "(?s)[ \t]*<div class=`"form-group[^`"]*`">\s*<label asp-for=`"$af`"[^>]*>.*?</label>.*?</div>\n?", '')
            $vt = [regex]::Replace($vt, "(?s)[ \t]*<div class=`"form-group form-check`">\s*<label class=`"form-check-label`">\s*<input class=`"form-check-input`" asp-for=`"$af`" />.*?</div>\n?", '')
        }
        # Agregar opcion vacia a selects para permitir FKs opcionales y evitar errores de seleccion
        $vt = [regex]::Replace($vt, '(<select asp-for="[^"]+" class\s*="form-control" asp-items="[^"]+">)(</select>)', '$1<option value="">-- Seleccione --</option>$2')
        [System.IO.File]::WriteAllText($vp, ($vt -replace "`n", "`r`n").TrimEnd() + "`r`n", $utf8NoBom)
    }

    # 2b. Index.cshtml, Details.cshtml, Delete.cshtml
    foreach ($vName in @('Index.cshtml', 'Details.cshtml', 'Delete.cshtml')) {
        $vp = Join-Path $entViewsDir $vName
        if (-not (Test-Path $vp)) { continue }
        $vt = ([System.IO.File]::ReadAllText($vp, $utf8NoBom)) -replace "`r`n", "`n"

        # Mostrar campo descriptivo en lugar de Id en propiedades de navegacion FK
        $vt = [regex]::Replace($vt, '(@Html\.DisplayFor\([^\)]+Navigation\.)(Id[A-Za-z0-9_]+)(\))', {
            param($m)
            $fkPk = $m.Groups[2].Value
            $disp = if ($pkToDisplay.ContainsKey($fkPk)) { $pkToDisplay[$fkPk] } else { $fkPk }
            "$($m.Groups[1].Value)$disp$($m.Groups[3].Value)"
        })

        # Si es entidad con secretos: quitar columnas secretas y enlaces Create/Edit/Delete
        if ($ent.IsSecret) {
            foreach ($sp in $secretProperties) {
                if ($vName -eq 'Index.cshtml') {
                    $vt = [regex]::Replace($vt, "(?s)[ \t]*<th>\s*@Html\.DisplayNameFor\(model => model\.$sp\)\s*</th>\n?", '')
                    $vt = [regex]::Replace($vt, "(?s)[ \t]*<td>\s*@Html\.DisplayFor\(modelItem => item\.$sp\)\s*</td>\n?", '')
                }
                else {
                    $vt = [regex]::Replace($vt, "(?s)[ \t]*<dt class = `"col-sm-2`">\s*@Html\.DisplayNameFor\(model => model\.$sp\)\s*</dt>\s*<dd class = `"col-sm-10`">\s*@Html\.DisplayFor\(model => model\.$sp\)\s*</dd>\n?", '')
                }
            }

            if ($vName -eq 'Index.cshtml') {
                $vt = [regex]::Replace($vt, '(?s)[ \t]*<p>\s*<a asp-action="Create">Create New</a>\s*</p>\n?', '')
                $vt = [regex]::Replace($vt, '[ \t]*<a asp-action="Edit"[^>]*>Edit</a>\s*\|\s*\n?', '')
                $vt = [regex]::Replace($vt, '\s*\|\s*<a asp-action="Delete"[^>]*>Delete</a>', '')
            }
            elseif ($vName -eq 'Details.cshtml') {
                $vt = [regex]::Replace($vt, '[ \t]*<a asp-action="Edit"[^>]*>Edit</a>\s*\|\s*', '')
            }
        }

        # Agregar paginacion al final de Index.cshtml
        if ($vName -eq 'Index.cshtml' -and $vt -notmatch '_Pagination') {
            $vt = $vt.TrimEnd() + "`n`n@await Html.PartialAsync(`"_Pagination`")`n"
        }

        [System.IO.File]::WriteAllText($vp, ($vt -replace "`n", "`r`n").TrimEnd() + "`r`n", $utf8NoBom)
    }
}

Write-Output "Parches aplicados exitosamente a $($entities.Count) controladores y sus carpetas de vistas."
