# Fase 3/4: Redes de Computadoras (RC)

> **Asignatura:** `IFD-1020` — Redes de Computadoras  
> **Docente Titular:** Ing. Javier Martínez Campos  
> **Proyecto:** *Book Tracker* — Plataforma Integral de Gestión de Lectura, Biblioteca Personal Física y Digital, Registro de Hábitos, Analítica Lectora y Comunidad Social  
> **Autores:**  
> • **Cesar Alexis De Luna Jiménez** (Estudiante A · Control: `24050023`)  
> • **Gabriela Natalia De León Alvarez** (Estudiante B · Control: `24050024`)  
> **Carrera:** Ingeniería Informática — V / VI Semestre · TecNM / Instituto Tecnológico Superior de Monclova

---

## 📌 Matriz de Cumplimiento contra Rúbrica Oficial TecNM (Criterios 3.1 a 3.4)

| Criterio y Ponderación | Descriptor de Nivel Excelente (Rúbrica TecNM) | Entregable en el Repositorio | Evidencia clave |
| :--- | :--- | :--- | :--- |
| **3.1 Modelo Jerárquico y Plan de Direccionamiento IP con VLSM**<br>`(25%)` | Topología LAN de 3 capas (Acceso, Distribución, Núcleo). Memoria de cálculo de subredes con VLSM y CIDR que optimiza las direcciones IPv4 y asigna gateways coherentes a cada área y a los servidores. | • 📄 [4.1_Arquitectura_Jerarquica_LAN.md](./4.1_Arquitectura_Jerarquica_LAN.md)<br>• 📄 [4.2_Topologia_Logica_y_Fisica.md](./4.2_Topologia_Logica_y_Fisica.md)<br>• 📄 [4.3_Memoria_Calculo_VLSM.md](./4.3_Memoria_Calculo_VLSM.md)<br>• 🐍 [calculo/vlsm.py](./calculo/vlsm.py) | Mismo equipo que el laboratorio de la escuela (routers 2911 y switches 2960): núcleo en `Router-Borde`, un router por bloque con *router-on-a-stick* (subinterfaces 802.1Q) y OSPF, 2 switches de distribución y 4 de acceso. 11 subredes en `192.168.10.0/24` con **232 de 256 direcciones usadas (90.6 %)**, 20 % de crecimiento, gateway en la primera IP útil y verificación automática sin traslapes. |
| **3.2 Cableado Estructurado y Especificación del SITE**<br>`(25%)` | Cableado según ANSI/TIA-568, 569 y 606: horizontal, backbone, cuarto de telecomunicaciones (SITE), puesta a tierra, racks, patch panels y condiciones ambientales. | • 📄 [4.4_Cableado_Estructurado_y_SITE.md](./4.4_Cableado_Estructurado_y_SITE.md)<br>• 🐍 [calculo/site.py](./calculo/site.py)<br>• 🖼️ Plano y racks (`RC03`, `RC04`) | 158 nodos Cat 6A (≤ 90 m), backbone 2 × OM4 de 12 hilos, SITE de 14 m² y TR de 8.4 m², racks de 42U con elevación, UPS 5 kVA en línea (15 min), 2 × 18 000 BTU/h N+1, TBB 1/0 AWG (TIA-607-D), etiquetado TIA-606-C clase 2 y lista de materiales. |
| **3.3 Configuración de Conmutación y Seguridad en Capa 2**<br>`(25%)` | Hardening riguroso: contraseñas cifradas en consola y VTY, banner legal, mitigación de colisiones y Port Security (sticky MAC, máximos y acción ante violación). | • 📄 [4.5_Seguridad_Conmutadores_y_Pruebas.md](./4.5_Seguridad_Conmutadores_y_Pruebas.md)<br>• 🧾 [configuraciones/](./configuraciones/) (10 archivos de comandos) | `enable secret`, usuarios con `secret`, consola con `login local`, VTY solo SSH v2 desde Gestión de TI, `login block-for`, `banner motd`, Port Security con **shutdown, restrict y protect**, PortFast + BPDU Guard, VLAN nativa sin uso y puertos libres apagados. |
| **3.4 Simulación y Verificación de Conectividad Extremo a Extremo**<br>`(25%)` | Archivo `.pkt` completamente operativo; pruebas de ping y traceroute, resolución de nombres y servicios, y aislamiento entre VLAN para proteger los servidores de base de datos. | • 🧪 `BookTracker_Red_Corporativa.pkt` (Anexo B)<br>• 📄 [4.5 §4 Matriz de pruebas](./4.5_Seguridad_Conmutadores_y_Pruebas.md)<br>• 📸 [evidencias/](./evidencias/) (14 capturas) | 25 equipos con todos los enlaces activos. 15 pruebas superadas: DHCP, NAT a Internet, DNS `booktracker.local` y web, traza entre bloques (`.1` → `.225` → `.230`), subinterfaces del *router-on-a-stick*, `SRV-APP` es el único que llega a SQL Server y PostgreSQL, usuarios e invitados bloqueados, SSH con banner, OSPF FULL y violación de Port Security en `err-disabled`. Captura del ICMP descartado en modo Simulación. |

> **Laboratorio físico:** la versión reducida para montar con el equipo de la escuela (router 2811, switch 2960, 3 subredes/VLAN, 4 PC y la PC servidor con Book Tracker) está en [laboratorio_fisico/](./laboratorio_fisico/README.md), con las configuraciones de ambos equipos, la preparación del servidor, las pruebas y la [evidencia fotográfica](./laboratorio_fisico/evidencias/README.md) de la práctica del 2 de diciembre de 2026.

> **Credenciales de laboratorio:** el `.pkt` y los archivos de `configuraciones/` usan contraseñas que existen **solo dentro de la simulación** (`admin-red` / `BT-Admin#2026`, enable `BT-Enable#2026`, Wi-Fi `BTInvitados2026`). No se usan en la aplicación ni en ningún otro sistema.

---

## 🗺️ Resumen de la red

![Topología lógica](diagramas/png/RC01_Topologia_Logica.png)

| VLAN | Área | Subred | Gateway |
|---|---|---|---|
| 10 | Operativa / Ventas | 192.168.10.0/26 | .1 |
| 50 | Invitados (Wi-Fi) | 192.168.10.64/26 | .65 |
| 20 | Finanzas / Activos | 192.168.10.128/27 | .129 |
| 40 | Gestión de TI | 192.168.10.160/28 | .161 |
| 30 | Granja de Servidores BD | 192.168.10.176/28 | .177 |
| 60 | DMZ (Nginx + ASP.NET Core) | 192.168.10.192/29 | .193 |
| 99 / 98 | Gestión de red | .200/29 · .208/29 | .201 · .209 |
| — | Loopbacks y 2 enlaces /30 entre routers | .216/29 · .224/30 y .228/30 | — |

---

## 🗂️ Estructura del Directorio RC

```text
RC/
├── 📘 README.md                                        # Índice y matriz de la rúbrica RC
├── 📑 Capitulo_IV_Infraestructura_de_Red_y_Comunicaciones_RC.pdf  # Capítulo consolidado (portada + 4.1 a 4.5)
├── 📄 4.1_Arquitectura_Jerarquica_LAN.md / .pdf         # Modelo de 3 capas, router por bloque y decisiones de diseño
├── 📄 4.2_Topologia_Logica_y_Fisica.md / .pdf           # Conexiones puerto a puerto, VLAN, direccionamiento y OSPF
├── 📄 4.3_Memoria_Calculo_VLSM.md / .pdf                # Cálculo VLSM/CIDR, tabla completa y comparación FLSM
├── 📄 4.4_Cableado_Estructurado_y_SITE.md / .pdf        # TIA-568/569/606/607, SITE, racks, UPS, clima y materiales
├── 📄 4.5_Seguridad_Conmutadores_y_Pruebas.md / .pdf    # Hardening, Port Security, ACL, pruebas y Anexo B
├── 🧪 BookTracker_Red_Corporativa.pkt                  # Simulación Cisco Packet Tracer 8.2+ (Anexo B)
├── 📁 calculo/
│   ├── vlsm.py                                         # Cálculo y verificación del plan VLSM
│   └── site.py                                         # Nodos, metraje, UPS, carga térmica y puesta a tierra
├── 📁 configuraciones/                                 # Comandos IOS completos de los 10 equipos de red
├── 📁 laboratorio_fisico/                              # Red física: router 2811 + switch 2960, 3 subredes, servidor y pruebas
│   ├── 01_Router-ISP.txt
│   ├── 02_Router-Borde.txt
│   ├── 03_Router-Usuarios.txt
│   ├── 04_Router-Servidores.txt
│   ├── 05_Switch-Distribucion-01.txt
│   ├── 06_Switch-Distribucion-02.txt
│   ├── 07_Switch-Acceso-01.txt
│   ├── 08_Switch-Acceso-02.txt
│   ├── 09_Switch-Acceso-03.txt
│   └── 10_Switch-Acceso-04.txt
├── 📁 diagramas/
│   ├── generar_diagramas.py                            # Genera RC03, RC04 y RC05
│   ├── 📁 mmd/                                         # Fuentes Mermaid (RC01, RC02)
│   └── 📁 png/                                         # RC01 Topología lógica · RC02 Modelo jerárquico ·
│                                                       # RC03 Plano de cableado · RC04 Racks · RC05 Mapa VLSM
└── 📁 evidencias/                                      # 14 capturas de Packet Tracer (pruebas 1 a 15)
```

---

## 🌐 Trazabilidad con las demás materias

| Materia | Relación con la red |
|---|---|
| **AMSI** | La DMZ y la granja de BD implementan el diagrama de despliegue `C03` (Nginx → ASP.NET Core → SQL Server / PostgreSQL). |
| **FBD** | Las ACL solo dejan abrir los puertos 1433 y 5432 desde `SRV-APP`, que es quien hace el *hot-swap* entre motores. |
| **TLI** | El `banner motd` cita el Art. 211 bis del CPF y el Código Penal de Coahuila; Port Security, SSH y Syslog son los controles de capa 2 de la matriz de mitigación 6.6. |
