[CmdletBinding()]
param(
    # preparar : IP fija 192.168.10.194/29 en el adaptador Ethernet, reglas del firewall y certificado HTTPS (pide permisos de administrador)
    # iniciar  : arranca Book Tracker para la red del laboratorio (https://booktracker.local y https://192.168.10.194)
    # estado   : revisa IP, ruta, firewall, certificado, puertos y si el router responde
    # revertir : deja el adaptador en DHCP y quita las reglas del firewall (pide permisos de administrador)
    [ValidateSet('preparar', 'iniciar', 'estado', 'revertir')]
    [string]$Accion = 'estado',
    # Nombre del adaptador (p. ej. "Ethernet 2"). Si se omite, se elige de la lista de adaptadores Ethernet.
    [string]$Adaptador = ''
)

$ErrorActionPreference = 'Stop'

# --- Datos del laboratorio (RC/laboratorio_fisico/README.md) ---
$IpServidor = '192.168.10.194'      # VLAN 60 DMZ, igual que SRV-NGINX en Packet Tracer
$Prefijo = 29                       # 192.168.10.192/29
$Gateway = '192.168.10.193'         # subinterfaz Fa0/0.60 del router 2811
$RedLaboratorio = '192.168.10.0/24'
$NombreSitio = 'booktracker.local'
$ReglaWeb = 'Book Tracker - Laboratorio (HTTPS y HTTP)'
$ReglaPing = 'Book Tracker - Laboratorio (ping)'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$appDir = Join-Path $repoRoot 'App'
$logDir = Join-Path $repoRoot '_claude_logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null

function Test-Admin {
    $p = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Request-Admin {
    if (Test-Admin) { return }
    Write-Host 'Se necesitan permisos de administrador: Windows va a preguntar, responde "Sí".'
    $argumentos = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Accion', $Accion)
    if ($Adaptador) { $argumentos += @('-Adaptador', "`"$Adaptador`"") }
    Start-Process powershell -Verb RunAs -ArgumentList $argumentos
    exit 0
}

function Get-AdaptadoresEthernet {
    @(Get-NetAdapter -Physical | Where-Object {
            $_.PhysicalMediaType -eq '802.3' -and
            $_.InterfaceDescription -notmatch 'VirtualBox|VMware|Hyper-V|Virtual|Bluetooth|TAP-|Loopback'
        } | Sort-Object Name)
}

function Select-Adaptador {
    if ($Adaptador) { return Get-NetAdapter -Name $Adaptador }
    $lista = Get-AdaptadoresEthernet
    if ($lista.Count -eq 0) { return $null }
    # Se sugiere el adaptador USB; si no está conectado, no se toca ningún adaptador sin confirmación
    $sugerido = 0
    for ($i = 0; $i -lt $lista.Count; $i++) {
        if ($lista[$i].InterfaceDescription -match 'USB') { $sugerido = $i + 1 }
    }
    Write-Host ''
    Write-Host 'Adaptadores Ethernet de esta PC:'
    for ($i = 0; $i -lt $lista.Count; $i++) {
        Write-Host ("  [{0}] {1} - {2} ({3})" -f ($i + 1), $lista[$i].Name, $lista[$i].InterfaceDescription, $lista[$i].Status)
    }
    Write-Host '  [0] Ninguno por ahora (solo firewall y certificado)'
    $r = Read-Host "Número del adaptador que va al switch [$sugerido]"
    if (-not $r) { $r = $sugerido }
    if ([int]$r -eq 0) { return $null }
    return $lista[[int]$r - 1]
}

function Get-AdaptadorConIpLaboratorio {
    $ip = Get-NetIPAddress -IPAddress $IpServidor -AddressFamily IPv4 -PolicyStore PersistentStore -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($ip) { return Get-NetAdapter -InterfaceIndex $ip.InterfaceIndex -ErrorAction SilentlyContinue }
    return $null
}

function Get-CertificadoLaboratorio {
    Get-ChildItem Cert:\CurrentUser\My |
        Where-Object { $_.Subject -eq "CN=$NombreSitio" -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date).AddDays(7) } |
        Sort-Object NotAfter -Descending | Select-Object -First 1
}

function Invoke-Netsh([string[]]$argumentos, [switch]$IgnorarError) {
    $salida = & netsh @argumentos 2>&1
    if ($LASTEXITCODE -ne 0 -and -not $IgnorarError) { throw "netsh $($argumentos -join ' '): $salida" }
}

function Set-IpLaboratorio($nic) {
    $alias = $nic.Name
    Write-Host "--- IP fija en '$alias' ($($nic.InterfaceDescription)) ---"
    # netsh guarda la IP aunque el adaptador todavía no tenga cable conectado
    Invoke-Netsh @('interface', 'ipv4', 'delete', 'route', "prefix=$RedLaboratorio", "interface=$alias", "nexthop=$Gateway", 'store=persistent') -IgnorarError
    Invoke-Netsh @('interface', 'ipv4', 'set', 'address', "name=$alias", 'source=static', "address=$IpServidor", 'mask=255.255.255.248')
    Invoke-Netsh @('interface', 'ipv4', 'set', 'dnsservers', "name=$alias", 'source=static', 'address=none', 'register=none') -IgnorarError
    # Sin puerta de enlace predeterminada: el Wi-Fi conserva Internet. Solo la red del
    # laboratorio (las otras VLAN) se alcanza por el router.
    Invoke-Netsh @('interface', 'ipv4', 'add', 'route', "prefix=$RedLaboratorio", "interface=$alias", "nexthop=$Gateway", 'metric=5', 'store=persistent')
    Write-Host "OK: $IpServidor/$Prefijo; ruta $RedLaboratorio vía $Gateway (el Wi-Fi no se toca)."
}

function Set-FirewallLaboratorio {
    Write-Host '--- Firewall de Windows ---'
    Get-NetFirewallRule -DisplayName $ReglaWeb, $ReglaPing -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    New-NetFirewallRule -DisplayName $ReglaWeb -Direction Inbound -Action Allow -Protocol TCP -LocalPort 80, 443 `
        -RemoteAddress $RedLaboratorio -Profile Any -Description 'Book Tracker en la red del laboratorio físico' | Out-Null
    New-NetFirewallRule -DisplayName $ReglaPing -Direction Inbound -Action Allow -Protocol ICMPv4 -IcmpType 8 `
        -RemoteAddress $RedLaboratorio -Profile Any -Description 'Ping desde la red del laboratorio físico' | Out-Null
    Write-Host "OK: entrada TCP 80/443 y ping permitidos solo desde $RedLaboratorio."
    $bloqueos = Get-NetFirewallRule -Direction Inbound -Action Block -Enabled True -ErrorAction SilentlyContinue |
        Where-Object { ($_ | Get-NetFirewallApplicationFilter).Program -match 'dotnet\.exe|BookTracker\.Web\.exe' }
    foreach ($b in $bloqueos) {
        Write-Host "AVISO: había una regla que bloqueaba '$($b.DisplayName)'; se desactiva."
        $b | Disable-NetFirewallRule
    }
}

function New-CertificadoLaboratorio {
    Write-Host '--- Certificado HTTPS ---'
    $cert = Get-CertificadoLaboratorio
    if (-not $cert) {
        $cert = New-SelfSignedCertificate -Subject "CN=$NombreSitio" -FriendlyName 'Book Tracker - Laboratorio' `
            -TextExtension @("2.5.29.17={text}DNS=$NombreSitio&DNS=localhost&IPAddress=$IpServidor&IPAddress=127.0.0.1",
                             '2.5.29.37={text}1.3.6.1.5.5.7.3.1') `
            -CertStoreLocation 'Cert:\CurrentUser\My' -KeyAlgorithm RSA -KeyLength 2048 -HashAlgorithm SHA256 `
            -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddYears(2)
        Write-Host "OK: certificado creado (válido hasta $($cert.NotAfter.ToString('yyyy-MM-dd')))."
    }
    else {
        Write-Host "OK: ya existía el certificado (válido hasta $($cert.NotAfter.ToString('yyyy-MM-dd')))."
    }
    # Copia pública (sin llave privada) por si se quiere instalar en las PC cliente para evitar el aviso
    $cer = Join-Path ([Environment]::GetFolderPath('Desktop')) 'booktracker-laboratorio.cer'
    Export-Certificate -Cert $cert -FilePath $cer -Force | Out-Null
    Write-Host "Copia pública del certificado: $cer"
}

function Show-Estado {
    Write-Host "=== Estado del servidor del laboratorio ($(Get-Date -Format s)) ==="
    $nic = Get-AdaptadorConIpLaboratorio
    if ($nic) {
        Write-Host "IP fija      : $IpServidor/$Prefijo en '$($nic.Name)' ($($nic.InterfaceDescription)) - enlace: $($nic.Status)"
        $ruta = Get-NetRoute -InterfaceIndex $nic.ifIndex -DestinationPrefix $RedLaboratorio -PolicyStore PersistentStore -ErrorAction SilentlyContinue
        Write-Host ("Ruta         : {0}" -f $(if ($ruta) { "$RedLaboratorio vía $Gateway" } else { 'FALTA (ejecuta preparar)' }))
    }
    else {
        Write-Host 'IP fija      : FALTA (conecta el adaptador y ejecuta preparar)'
    }
    $fw = Get-NetFirewallRule -DisplayName $ReglaWeb, $ReglaPing -ErrorAction SilentlyContinue
    Write-Host ("Firewall     : {0} de 2 reglas" -f @($fw).Count)
    $cert = Get-CertificadoLaboratorio
    Write-Host ("Certificado  : {0}" -f $(if ($cert) { "CN=$NombreSitio, vence $($cert.NotAfter.ToString('yyyy-MM-dd'))" } else { 'FALTA (ejecuta preparar)' }))
    foreach ($puerto in 80, 443) {
        $l = Get-NetTCPConnection -State Listen -LocalPort $puerto -ErrorAction SilentlyContinue | Select-Object -First 1
        $quien = if ($l) { (Get-Process -Id $l.OwningProcess -ErrorAction SilentlyContinue).ProcessName } else { 'libre' }
        Write-Host ("Puerto {0,-5} : {1}" -f $puerto, $quien)
    }
    foreach ($svc in Get-Service | Where-Object { $_.Name -match 'postgresql|MSSQL\$|MSSQLSERVER' }) {
        Write-Host ("Servicio BD  : {0} {1}" -f $svc.Name, $svc.Status)
    }
    if ($nic -and $nic.Status -eq 'Up') {
        $ok = Test-Connection -ComputerName $Gateway -Count 2 -Quiet -ErrorAction SilentlyContinue
        Write-Host ("Router .193  : {0}" -f $(if ($ok) { 'responde' } else { 'NO responde (revisa cable, puerto Fa0/5 del switch y la configuración del router)' }))
    }
}

function Start-Laboratorio {
    if (-not (Get-CertificadoLaboratorio)) { throw 'Falta el certificado HTTPS: ejecuta primero laboratorio-preparar.cmd.' }
    $env:PATH = "$env:LocalAppData\Microsoft\dotnet;$env:USERPROFILE\.dotnet\tools;$env:PATH"
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
    Write-Host '--- Deteniendo otras instancias de Book Tracker ---'
    Get-Process -Name BookTracker.Web -ErrorAction SilentlyContinue | Stop-Process -Force
    # También un 'dotnet run' anterior que todavía esté compilando o arrancando
    Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.CommandLine -match 'BookTracker\.Web' } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 2
    foreach ($puerto in 80, 443) {
        $l = Get-NetTCPConnection -State Listen -LocalPort $puerto -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($l) { throw "El puerto $puerto lo usa '$((Get-Process -Id $l.OwningProcess).ProcessName)'. Ciérralo y vuelve a intentar." }
    }
    if (-not (Get-AdaptadorConIpLaboratorio)) {
        Write-Host "AVISO: esta PC todavía no tiene la IP $IpServidor; las otras computadoras no la van a encontrar."
    }
    Write-Host ''
    Write-Host '=================================================================='
    Write-Host '  Book Tracker - servidor del laboratorio'
    Write-Host "  Desde las PC del laboratorio:  https://$NombreSitio   o   https://$IpServidor"
    Write-Host '  Desde esta PC:                 https://localhost'
    Write-Host '  (El navegador avisará del certificado: Avanzado -> Continuar)'
    Write-Host '  Para detener el servidor cierra esta ventana o presiona Ctrl+C.'
    Write-Host '=================================================================='
    Write-Host ''
    $env:ASPNETCORE_ENVIRONMENT = 'Laboratorio'
    Set-Location $appDir
    # La salida se reenvía con Write-Host para que también quede en _claude_logs/laboratorio-iniciar.log
    $ErrorActionPreference = 'Continue'   # los avisos de dotnet en stderr no deben detener el servidor
    dotnet run --project BookTracker.Web --no-launch-profile 2>&1 | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { throw "Book Tracker terminó con código $LASTEXITCODE (revisa los mensajes de arriba)." }
}

function Undo-Laboratorio {
    Write-Host '--- Revirtiendo la configuración del laboratorio ---'
    $nic = Get-AdaptadorConIpLaboratorio
    if (-not $nic -and $Adaptador) { $nic = Get-NetAdapter -Name $Adaptador }
    if ($nic) {
        $alias = $nic.Name
        Invoke-Netsh @('interface', 'ipv4', 'delete', 'route', "prefix=$RedLaboratorio", "interface=$alias", "nexthop=$Gateway", 'store=persistent') -IgnorarError
        Invoke-Netsh @('interface', 'ipv4', 'set', 'address', "name=$alias", 'source=dhcp')
        Invoke-Netsh @('interface', 'ipv4', 'set', 'dnsservers', "name=$alias", 'source=dhcp') -IgnorarError
        Write-Host "OK: '$alias' vuelve a obtener IP automáticamente (DHCP)."
    }
    else {
        Write-Host "No hay ningún adaptador con $IpServidor."
    }
    Get-NetFirewallRule -DisplayName $ReglaWeb, $ReglaPing -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    Write-Host 'OK: reglas del firewall del laboratorio eliminadas. (El certificado se conserva; no estorba.)'
}

$log = Join-Path $logDir "laboratorio-$Accion.log"
if ($Accion -in @('preparar', 'revertir')) { Request-Admin }
Start-Transcript -Path $log -Force | Out-Null
$codigo = 0
try {
    switch ($Accion) {
        'preparar' {
            $nic = Select-Adaptador
            if ($nic) { Set-IpLaboratorio $nic }
            else { Write-Host 'AVISO: no se configuró ningún adaptador. Conecta el adaptador USB a Ethernet y vuelve a ejecutar preparar para poner la IP fija.' }
            Set-FirewallLaboratorio
            New-CertificadoLaboratorio
            Write-Host ''
            Show-Estado
            Write-Host ''
            Write-Host '=== RESULTADO: OK (preparar) ==='
        }
        'estado' { Show-Estado }
        'revertir' { Undo-Laboratorio; Write-Host '=== RESULTADO: OK (revertir) ===' }
        'iniciar' { Start-Laboratorio }
    }
}
catch {
    Write-Host "=== RESULTADO: ERROR ($Accion) ==="
    Write-Host $_.Exception.Message
    $codigo = 1
}
finally {
    Stop-Transcript | Out-Null
}
if ($Accion -ne 'iniciar' -or $codigo -ne 0) {
    Write-Host ''
    Read-Host 'Presiona Enter para cerrar'
}
exit $codigo
