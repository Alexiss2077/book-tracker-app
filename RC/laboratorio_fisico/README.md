# Laboratorio físico: Book Tracker en una red real

Versión física y reducida de la red del capítulo IV, armada con el equipo del laboratorio de la escuela: **1 router Cisco 2811, 1 switch Catalyst 2960, 4 computadoras cliente y 1 PC como servidor**. Hay **3 subredes**, una por VLAN: Ventas, Invitados y DMZ (servidor). La IP de administración del switch va dentro de la subred del servidor, así que no hace falta una cuarta subred. El router hace *router-on-a-stick*, como `Router-Usuarios` y `Router-Servidores` en Packet Tracer. Aquí un solo router cumple ambos papeles.

## 1. Topología y direccionamiento

```
                 Router-Lab (2811)
                   Fa0/0  (troncal 802.1Q: VLAN 10, 50, 60; nativa 998)
                     |
                  Fa0/24
                 Switch-Lab (2960)
   Fa0/1   Fa0/2   Fa0/3   Fa0/4        Fa0/5
     |       |       |       |            |
   PC-1    PC-2    PC-3    PC-4      SERVIDOR (tu PC)
   \_ VLAN 10 _/   \_ VLAN 50 _/      VLAN 60
     VENTAS          INVITADOS          DMZ
```

| VLAN | Nombre | Red | Gateway (subinterfaz del 2811) | Equipos | Direcciones |
|---|---|---|---|---|---|
| 10 | VENTAS | 192.168.10.0/26 | 192.168.10.1 (`Fa0/0.10`) | PC-1, PC-2 | DHCP del router (desde .11) |
| 50 | INVITADOS | 192.168.10.64/26 | 192.168.10.65 (`Fa0/0.50`) | PC-3, PC-4 | DHCP del router (desde .71) |
| 60 | DMZ | 192.168.10.192/29 | 192.168.10.193 (`Fa0/0.60`) | Servidor y gestión del switch | **192.168.10.194** (servidor) y **.195** (Switch-Lab), fijas |

Además hay dos VLAN sin subred: la **998** (nativa del troncal, sin equipos; `Fa0/0.998 native` en el router) y la **999** (destino de los puertos apagados).

Las redes, gateways e IP del servidor son las mismas del diseño (VLSM de la sección 4.3), así que lo que se muestra en físico coincide con la simulación.

**Reglas de seguridad que se pueden demostrar:**
- Ventas entra a Book Tracker y puede hacer ping al servidor.
- Invitados solo entra a la web de Book Tracker: no puede hacer ping al servidor ni llegar a Ventas (`ACL-INVITADOS-ENTRADA`).
- La subred del servidor solo recibe HTTP/HTTPS, y ping desde Ventas (`ACL-PROTEGE-DMZ`); desde otras redes nadie llega a la administración del switch.
- Cada puerto de usuario acepta un solo equipo (Port Security).
- El router y el switch solo aceptan SSH desde el servidor; los puertos que no se usan están apagados.
- El router resuelve `booktracker.local` para las PC cliente (DNS local con `ip host`), así que no hace falta escribir la IP.

## 2. Material

- Router Cisco 2811 y switch Catalyst 2960 (24 puertos).
- 6 cables UTP directos: 4 PC, el servidor y router ↔ switch.
- Cable de consola (RJ-45 a DB-9, con adaptador USB-serial si la PC no tiene puerto serie) y PuTTY o TeraTerm: 9600 baudios, 8 bits, sin paridad, 1 bit de parada.
- En el servidor: el adaptador USB a Ethernet, el cargador y el proyecto con la base de datos ya cargada (`reset-demo`).

## 3. Preparar el servidor (una sola vez, antes de ir al laboratorio)

En la PC que hará de servidor, con el **adaptador USB a Ethernet conectado**:

1. Doble clic en `App/tools/laboratorio-preparar.cmd`. Windows pide permisos de administrador: responde **Sí**. El script muestra los adaptadores Ethernet y pregunta cuál va al switch (sugiere el USB; con 0 no toca ninguno).
2. El script hace tres cosas:
   - Pone la IP fija **192.168.10.194/29** en ese adaptador, sin puerta de enlace predeterminada. Así el Wi-Fi conserva Internet y solo la red del laboratorio se alcanza por el router (ruta `192.168.10.0/24` vía `192.168.10.193`).
   - Abre en el firewall de Windows los puertos **TCP 80 y 443** y el **ping**, solo para `192.168.10.0/24`.
   - Crea un certificado HTTPS propio para `booktracker.local` y `192.168.10.194`, y deja una copia pública en el Escritorio (`booktracker-laboratorio.cer`).
3. `App/tools/laboratorio-estado.cmd` muestra el estado: IP, ruta, firewall, certificado, puertos, servicios de PostgreSQL y SQL Server y, ya conectado, si el router responde.

> La app exige HTTPS para iniciar sesión (cookie `Secure`). Por eso el servidor atiende en `https://`, con un certificado propio. Las PC cliente mostrarán un aviso la primera vez: **Configuración avanzada → Continuar a booktracker.local**. Para quitar el aviso, se puede instalar `booktracker-laboratorio.cer` en cada PC (*Entidades de certificación raíz de confianza*). Es opcional.

## 4. Configurar el switch y el router (por consola)

1. **Switch:** conectar el cable de consola. Si el equipo tiene configuración previa, limpiarlo:
   ```
   enable
   delete flash:vlan.dat
   erase startup-config
   reload
   ```
   Responder `no` al diálogo inicial y pegar completo [`Switch-2960_Laboratorio.txt`](Switch-2960_Laboratorio.txt).
2. **Router:** limpiar igual (`erase startup-config` y `reload`; no hay `vlan.dat`), responder `no` y pegar completo [`Router-2811_Laboratorio.txt`](Router-2811_Laboratorio.txt).
3. Ambos archivos terminan en `write memory`, así que la configuración se conserva al apagar.

Si el IOS no tiene cifrado (no es k9), los comandos `crypto key`/`ip ssh` marcan error y el acceso remoto queda deshabilitado. Todo lo demás funciona, y la administración se hace por consola.

## 5. Cablear y arrancar

| Cable | Desde | Hacia |
|---|---|---|
| Directo | Router-Lab `Fa0/0` | Switch-Lab `Fa0/24` |
| Directo | PC-1 / PC-2 | Switch-Lab `Fa0/1` / `Fa0/2` (Ventas) |
| Directo | PC-3 / PC-4 | Switch-Lab `Fa0/3` / `Fa0/4` (Invitados) |
| Directo | Servidor (adaptador USB) | Switch-Lab `Fa0/5` (DMZ) |

1. En el servidor, doble clic en `App/tools/laboratorio-iniciar.cmd`. Deja la ventana abierta: es el servidor. Si Windows pregunta por el firewall para `dotnet`, elige **Permitir**. La ventana muestra las direcciones:
   - Desde las PC: `https://booktracker.local` o `https://192.168.10.194`
   - Desde el servidor: `https://localhost`
2. Las PC cliente deben tener la red en **IP automática (DHCP)**. Si en la escuela tienen IP fija, cambiarla a automática; al terminar, se regresa como estaba.
3. Desactivar la suspensión del servidor mientras dure la práctica y dejarlo conectado al cargador.

## 6. Pruebas

| # | Prueba | Dónde | Resultado esperado |
|---|---|---|---|
| 1 | `ipconfig` | PC-1 y PC-3 | Ventas recibe 192.168.10.11 en adelante (gateway .1); Invitados recibe 192.168.10.71 en adelante (gateway .65) |
| 2 | `nslookup booktracker.local` | PC-1 | Responde 192.168.10.194 (servidor DNS: el router) |
| 3 | Abrir `https://booktracker.local` e iniciar sesión | Las 4 PC | Entra a Book Tracker |
| 4 | `ping 192.168.10.194` | PC-1 (Ventas) | Responde |
| 5 | `ping 192.168.10.194` | PC-3 (Invitados) | No responde: la ACL de invitados solo deja pasar la web |
| 6 | `ping` a la IP de PC-1 | PC-3 | No responde: Invitados no llega a Ventas |
| 7 | `show ip dhcp binding` | Router-Lab | Las 4 PC con su IP |
| 8 | `show ip interface brief` | Router-Lab | `Fa0/0.10`, `.50` y `.60` en `up/up` |
| 9 | `show interfaces trunk` y `show vlan brief` | Switch-Lab | `Fa0/24` troncal con 10, 50, 60 y 998; los puertos de cada VLAN |
| 10 | `show port-security` | Switch-Lab | Un equipo aprendido (sticky) por puerto de usuario |
| 11 | `show access-lists` | Router-Lab | Los contadores de las ACL suben con las pruebas 3 a 6 |
| 12 | `ssh -l admin-red 192.168.10.195` | Servidor | Entra al switch y muestra el aviso legal (solo si el IOS tiene SSH) |

## 7. Al terminar

- Cerrar la ventana del servidor detiene Book Tracker.
- `App/tools/laboratorio-revertir.cmd` regresa el adaptador a IP automática y quita las reglas del firewall (pide permisos de administrador). El certificado se conserva y no estorba.

## 8. Problemas comunes

| Síntoma | Causa probable | Solución |
|---|---|---|
| La PC no recibe IP (169.254.x.x) | Puerto equivocado, troncal caído o la PC tiene IP fija | Revisar el cable y el puerto; `show interfaces trunk` en el switch; poner la PC en DHCP |
| Un puerto de usuario dejó de pasar tráfico | Se conectó otra PC en ese puerto (Port Security, `restrict`) | En el switch: `clear port-security sticky interface Fa0/x` |
| `booktracker.local` no abre | La PC no usa el DNS del router | Usar `https://192.168.10.194` |
| La página no carga desde las PC, pero sí en el servidor | Firewall de Windows o servidor sin la IP fija | Ejecutar `laboratorio-estado.cmd` y, si falta algo, `laboratorio-preparar.cmd` |
| No se puede iniciar sesión | Se entró por `http://` | Entrar con `https://` (el servidor redirige solo) |
| `laboratorio-iniciar.cmd` dice que el puerto 80 o 443 está ocupado | Otro programa (IIS, Skype, etc.) usa el puerto | Cerrar ese programa y volver a iniciar |

## 9. Evidencia

La práctica se realizó el 2 de diciembre de 2026 y funcionó completa. Las fotos, la tabla de resultados y el documento en PDF están en [evidencias/](evidencias/README.md).
