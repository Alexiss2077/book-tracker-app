# Evidencia del laboratorio físico (2 de diciembre de 2026)

La red física funcionó con equipo real: las PC de la escuela recibieron IP por DHCP, resolvieron `booktracker.local` con el DNS del router y entraron a Book Tracker por HTTPS en el servidor de la DMZ. El documento completo con los pasos y las fotos está en [Evidencia_laboratorio_fisico.pdf](Evidencia_laboratorio_fisico.pdf). La guía y las configuraciones usadas están en [../README.md](../README.md).

| Paso | Foto | Qué muestra |
|---|---|---|
| 2. Configurar el switch 2960 | [01_switch_configuracion_consola.jpg](01_switch_configuracion_consola.jpg) | Consola del switch al terminar: `interface Vlan60` con 192.168.10.195 255.255.255.248, `ip default-gateway 192.168.10.193`, `access-list 10` (SSH solo desde el servidor), `line con 0` y `write memory`. |
| 3. Conectar los cables | [02_rack_cableado.jpg](02_rack_cableado.jpg) | Rack del laboratorio con los equipos Cisco y los cables conectados; en la laptop, la guía abierta en "Paso 5: conectar los cables de red". |
| 4. Iniciar el servidor | [03_servidor_iniciado.jpg](03_servidor_iniciado.jpg) | La laptop servidor (2:30 p. m.) con `laboratorio-iniciar.cmd` corriendo y las direcciones de acceso: `https://booktracker.local`, `https://192.168.10.194` y `https://localhost`. |
| 5. Verificar la IP de las PC | [04_pcs_ipconfig_dhcp.jpg](04_pcs_ipconfig_dhcp.jpg) | Dos PC con `ipconfig`: 192.168.10.71 y 192.168.10.72, máscara 255.255.255.192, puerta de enlace 192.168.10.65 y sufijo DNS `booktracker.local` (VLAN 50 Invitados). |
| 6. Entrar a la app | [05_app_desde_pc_escuela.jpg](05_app_desde_pc_escuela.jpg) | Panel principal de Book Tracker en una PC de la escuela (2:59 p. m.) con una cuenta nueva y un libro en progreso; el aviso "No seguro" se debe al certificado autofirmado, la conexión va cifrada por HTTPS. |

## Resultado de las pruebas

| Prueba | Resultado | Evidencia |
|---|---|---|
| Configuración del switch guardada | Correcta | Foto 01 |
| Cableado según la tabla | Correcto | Foto 02 |
| Servidor escuchando en 80 y 443 | Correcto | Foto 03 |
| DHCP en la VLAN de Invitados | IP .71 y .72, gateway .65 | Foto 04 |
| Nombre `booktracker.local` desde las PC | Resuelve al servidor | Fotos 04 y 05 |
| Acceso por HTTPS, registro e inicio de sesión | Correcto | Foto 05 |
