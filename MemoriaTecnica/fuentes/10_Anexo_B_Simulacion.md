# Anexo B — Archivo de Topología y Simulación de Red (.pkt)

El archivo `BookTracker_Red_Corporativa.pkt` contiene la red completa del Capítulo IV en Cisco Packet Tracer y **está adjunto a este PDF** junto con los comandos de configuración de los 10 equipos de red. También está en la carpeta `RC/` del repositorio.

<!-- TABLA_ANEXO_B -->

![Topología en Packet Tracer](../../RC/evidencias/01_Topologia_completa_PacketTracer.png)

## Contenido de la simulación

| Elemento | Cantidad y detalle |
|---|---|
| Routers (2911) | 4: `Router-ISP` (Internet simulada), `Router-Borde` (NAT/PAT), `Router-Usuarios` y `Router-Servidores` (un router por bloque con *router-on-a-stick*: subinterfaces 802.1Q, OSPF, ACL y DHCP) |
| Switches de distribución (2960) | 2: `Switch-Distribucion-01/02` (troncales 802.1Q hacia el router de su bloque) |
| Switches de acceso | 4: `Switch-Acceso-01` a `04` (Port Security) |
| Servidores | 6: SQL Server, PostgreSQL, DNS/Syslog/NTP, Nginx, aplicación e Internet |
| Clientes | 5 PC, 1 punto de acceso Wi-Fi, 1 teléfono y 1 laptop para la prueba de Port Security |

> **Credenciales de laboratorio** (existen solo dentro de la simulación): usuario `admin-red` / `BT-Admin#2026`; enable `BT-Enable#2026`; Wi-Fi `BT-Invitados` / `BTInvitados2026`.

## Uso del archivo

1. Abrir el archivo con **Cisco Packet Tracer 8.2 o superior**. Después de unos segundos todos los enlaces quedan en verde.
2. **Conectividad:** en cualquier PC, *Desktop → Command Prompt*, ejecutar `ping`, `tracert` o `nslookup booktracker.local`; en *Web Browser*, abrir `http://booktracker.local`.
3. **Administración:** desde `PC-TI-01`, `ssh -l admin-red 192.168.10.202` (Switch-Acceso-01). Desde cualquier otra PC la conexión se rechaza.
4. **Port Security:** conectar `LAPTOP-INTRUSO` en lugar de `PC-FINANZAS-01` en `Switch-Acceso-02 Fa0/1`; el puerto pasa a `err-disabled`. Restaurar con `shutdown` y `no shutdown` en la interfaz.
5. **Captura de tráfico:** modo *Simulation*, filtro ICMP, PDU simple de `PC-VENTAS-01` a `SRV-SQLSERVER`: el paquete se descarta en `Router-Servidores`.

El procedimiento detallado y la matriz de las 15 pruebas con sus capturas están en la sección 4.5 (Capítulo IV).
