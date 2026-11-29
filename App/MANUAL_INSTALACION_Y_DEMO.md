# Anexo C — Manual de Instalación, Puesta a Punto, Operación Multi-SGBD y Guion de Demostración (*Book Tracker*)

> **Proyecto Integrador V Semestre:** *Book Tracker* · TecNM / Instituto Tecnológico Superior de Monclova  
> **Stack:** C#, .NET 10, ASP.NET Core MVC (Vistas Razor), Entity Framework Core 10, PostgreSQL 18 + SQL Server 2022  
> **Autores:** Cesar Alexis De Luna Jiménez (Estudiante A · A1–A9) & Gabriela Natalia De León Alvarez (Estudiante B · B1–B9)

---

## 1. Requisitos del Sistema

1. **.NET 10 SDK** (`10.0.x`) instalado en `PATH` (o `%LocalAppData%\Microsoft\dotnet`).
2. **PostgreSQL 18** ejecutándose en `localhost:5432` con la base de datos `book_tracker`, extensión `pgcrypto` habilitada y herramienta CLI `psql` disponible (`C:\Program Files\PostgreSQL\18\bin`).
3. **Microsoft SQL Server 2022** ejecutándose en `localhost:1433` con autenticación integrada de Windows (`-E`) y herramienta CLI `sqlcmd`.
4. *(Opcional)* **Node.js + `npx`** para regenerar PNGs a partir de fuentes Mermaid (`.mmd`).

---

## 2. Configuración de Secretos (`dotnet user-secrets`)

Ninguna contraseña, cadena de conexión ni llave criptográfica se guarda en archivos del repositorio. Configúralos en el almacén local de secretos de `App/BookTracker.Web` (`UserSecretsId: 99e8e1b2-5211-4409-8133-0927f7e09029`):

```powershell
dotnet user-secrets --project App\BookTracker.Web set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=book_tracker;Username=booktracker_app;Password=<PASSWORD_PG>"
dotnet user-secrets --project App\BookTracker.Web set "ConnectionStrings:SqlServer" "Server=localhost;Database=book_tracker;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
dotnet user-secrets --project App\BookTracker.Web set "Security:TotpKey" "<CLAVE_AES_256_BASE64_32_BYTES>"
```

Para generar una llave AES-256 válida de 32 bytes en Base64:

```powershell
[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Minimum 0 -Maximum 256 }))
```

---

## 3. Paso Obligatorio Antes de Presentar: Reinicio Limpio de Demostración (`reset-demo`)

Antes de la evaluación o demostración en vivo (y siempre que se recreen las bases con los scripts `01_ddl` y `02_dml` de `FBD/scripts/`), ejecuta `App/reset-demo.ps1`. Este script:

1. Recrea desde cero la base `book_tracker` en **SQL Server 2022** con `FBD/scripts/sqlserver/01_ddl_book_tracker_sqlserver.sql` y `02_dml_datos_muestra_sqlserver.sql`.
2. Recrea desde cero las 100 tablas en **PostgreSQL 18** con `FBD/scripts/postgresql/01_ddl_book_tracker_postgresql.sql` y `02_dml_datos_muestra_postgresql.sql`.
3. Ejecuta `seed-demo-passwords` leyendo la contraseña demo desde la variable de entorno `$env:BT_DEMO_PASSWORD` (hasheada con Argon2id en ambos motores, sin escribirse en disco).
4. Ejecuta `seed-rbac-permissions` aplicando la matriz RBAC oficial (con baja lógica `INACTIVO` de asignaciones heredadas fuera de matriz y asignación de `LECTOR_PREMIUM` adicional para `gabriela_deleon`).
5. Ejecuta `verify-demo-logins` para comprobar el inicio de sesión real en ambos motores.
6. Ejecuta `verify-100-tables` y compara los conteos de las **100 tablas** entre PostgreSQL 18 y SQL Server 2022 exigiendo `diferencias = 0`.

```powershell
$env:BT_DEMO_PASSWORD = "<CONTRASEÑA_DEMO>"
powershell -ExecutionPolicy Bypass -File .\App\reset-demo.ps1
Remove-Item Env:\BT_DEMO_PASSWORD
```

> Si en cualquier momento se restauran manualmente los scripts SQL de `FBD/scripts/`, vuelve a correr al menos `seed-demo-passwords`, `seed-rbac-permissions` y `verify-100-tables`.

---

## 4. Ejecución de la Aplicación Web y Pruebas

```powershell
# Compilar y ejecutar la suite completa de 62 pruebas (PostgreSQL 18 + SQL Server 2022)
dotnet test App\BookTracker.sln

# Iniciar la aplicación ASP.NET Core MVC
dotnet run --project App\BookTracker.Web
```

La navegación principal está organizada por módulos: **Inicio** (`/`), **Catálogo** (`/Catalog`), **Mi lectura** (Biblioteca, Lectura y Notas, Reseñas, Metas y Hábitos, Estadísticas), **Comunidad** (Clubes, Notificaciones), **Legal** (Privacidad, Derechos ARCO, Créditos) y **Administración** (Panel A1–B9 `/Admin`, Submódulos y Hot-Swap `/Admin/HotSwap`, visibles solo con permiso explícito).

---

## 5. Arquitectura *Hot-Swap* y Sincronización de los Dos `hotswap_config.json`

Existen **dos archivos independientes `hotswap_config.json`** en el repositorio:

| Archivo | Consumidor | Campo clave | Propósito |
| :--- | :--- | :--- | :--- |
| `App/BookTracker.Web/hotswap_config.json` | App web ASP.NET Core (`IOptionsMonitor<HotSwapOptions>` y `/Admin/HotSwap`) | `"active_engine"` (`"postgresql"` \| `"sqlserver"`) | Conmuta el proveedor `DbContext` (`Npgsql` vs. `SqlServer`) en tiempo de ejecución sin reiniciar Kestrel e invalida cookies previas por seguridad mediante `HotSwapEpochProvider`. |
| `FBD/scripts/hotswap/hotswap_config.json` | Script CLI `FBD/scripts/hotswap/hotswap_manager.ps1` | `"active_engine"` (`"postgresql"` \| `"sqlserver"`) | Indica al administrador de consola qué juego de scripts `01`–`04` ejecutar (`Status`, `Switch`, `VerifyStatic`, `RunQueries`, `Deploy`). |

**Cómo mantenerlos sincronizados:**
- Al cambiar de motor desde la UI (`/Admin/HotSwap`), solo se actualiza `App/BookTracker.Web/hotswap_config.json`.
- Si vas a usar posteriormente `FBD/scripts/hotswap/hotswap_manager.ps1` en consola, ejecuta también:
  ```powershell
  .\FBD\scripts\hotswap\hotswap_manager.ps1 -Action Switch -TargetEngine sqlserver
  ```
  (o `postgresql`) para que ambos archivos reflejen el mismo `"active_engine"`. En producción y demostración estándar ambos deben iniciar en `"postgresql"`.

---

## 6. Usuarios Demo y Matriz RBAC Oficial

### 6.1 Cuentas de Demostración (sin contraseñas en el repositorio)

Todas las cuentas demo reciben su hash Argon2id mediante `seed-demo-passwords` leyendo `$env:BT_DEMO_PASSWORD`:

| ID | Usuario (`nombre_usuario`) | Rol(es) Activo(s) | Uso en Demostración |
| :---: | :--- | :--- | :--- |
| `1` | `cesar_deluna` | `ADMIN_SISTEMA` | Administración total (20 permisos), 2FA TOTP, alta/edición de catálogo, bitácoras y *Hot-Swap*. |
| `2` | `gabriela_deleon` | `OFICIAL_PRIVACIDAD` + `LECTOR_PREMIUM` | Resolución ARCO (`/Privacy/Officer`), bitácora y demostración completa de módulos de lectura (B1–B8). |
| `3`–`6` | `carlos_mendoza`, `lucia_ramirez`, `diego_herrera`, `sofia_vargas` | `LECTOR_PREMIUM` | Lectura completa, alta de obras (`CAT_CREAR_LIBRO`) e importación CSV (`BIB_IMPORTAR_CSV`). |
| `7`–`10` | `andres_castro`, `valeria_morales`, `mateo_navarro`, `camila_ortiz` | `MODERADOR_CLUB` | Lectura completa más moderación de foros en clubes (`CLU_MODERAR_FORO`). |
| `11`–`13` | `sebastian_cruz`, `mariana_flores`, `alejandro_reyes` | `CURADOR_CATALOGO` | Curaduría bibliográfica (`CAT_*`) + lectura; **sin `ARCO_RESOLVER`** (separación de funciones). |
| `14`–`20` | `paula_guerrero` .. `renata_aguirre` | `LECTOR_ESTANDAR` | Biblioteca personal, sesiones, notas, reseñas, metas, logros y clubes; recibe `403` en catálogo/importación/admin. |

### 6.2 Matriz Oficial de Control de Acceso (RBAC)

Definida conforme a `AMSI/diagramas/mmd/D00_Jerarquia_Actores.mmd` y el principio de separación de funciones de `TLI`:

| Permiso (`permiso`) | ADMIN_SISTEMA | OFICIAL_PRIVACIDAD | MODERADOR_CLUB | CURADOR_CATALOGO | LECTOR_PREMIUM | LECTOR_ESTANDAR |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `SEC_GESTION_USUARIOS` | ✅ | — | — | — | — | — |
| `SEC_GESTION_SESIONES` | ✅ | — | — | — | — | — |
| `SEC_DESBLOQUEO_CUENTA` | ✅ | — | — | — | — | — |
| `ARCO_RESOLVER` | ✅ | ✅ | — | — | — | — |
| `ARCO_VER_CONSENTIMIENTOS` | ✅ | ✅ | — | — | — | — |
| `CAT_CREAR_LIBRO` | ✅ | — | — | ✅ | ✅ | — |
| `CAT_EDITAR_LIBRO` | ✅ | — | — | ✅ | — | — |
| `CAT_GESTION_AUTORES` | ✅ | — | — | ✅ | — | — |
| `BIB_GESTION_PROPIA` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `BIB_IMPORTAR_CSV` | ✅ | — | ✅ | ✅ | ✅ | — |
| `BIB_GESTION_COPIAS` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `LEC_REGISTRAR_SESION` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `LEC_GESTION_NOTAS` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `COM_PUBLICAR_RESENA` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `COM_COMENTAR_RESENA` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `HAB_GESTION_METAS` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `GAM_VER_LOGROS` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `CLU_CREAR_CLUB` | ✅ | — | ✅ | ✅ | ✅ | ✅ |
| `CLU_MODERAR_FORO` | ✅ | — | ✅ | — | — | — |
| `AUD_CONSULTAR_BITACORA` | ✅ | ✅ | — | — | — | — |

### 6.3 Acceso al Panel Administrativo (`/Admin` y sus 100 CRUD)

Los CRUD de `/Admin` muestran registros de **todos** los usuarios, por eso los permisos de lector no bastan para abrirlos. El filtro global `AdminAreaAuthorizationFilter` (`App/BookTracker.Web/Security/AdminAreaAccess.cs`) aplica estas reglas además del permiso propio de cada controlador:

| Entidades del panel cuyo permiso es… | Quién puede abrir su CRUD en `/Admin` |
| :--- | :--- |
| `SEC_*`, `ARCO_*`, `AUD_*`, `CAT_EDITAR_LIBRO`, `CAT_GESTION_AUTORES`, `CLU_MODERAR_FORO` | El rol que tenga ese permiso (administrador, Oficial de Privacidad, curador o moderador). |
| `CAT_CREAR_LIBRO` (catálogo compartido) | Solo quien tenga `CAT_EDITAR_LIBRO` (curador o administrador). |
| Permisos de lector (`BIB_*`, `LEC_*`, `COM_*`, `HAB_*`, `GAM_*`, `CLU_CREAR_CLUB`) | Solo `ADMIN_SISTEMA`. Los lectores gestionan sus propios datos desde Mi Biblioteca, Lectura, Reseñas, Metas y Clubes. |

La página `/Admin` exige al menos un permiso de personal y solo lista las tablas que el usuario puede abrir; el enlace *Hot-Swap* solo aparece para `ADMIN_SISTEMA`. La prueba `AdminArea_ReaderPermissionsDoNotGrantAdminCrud_OnlyStaff_OnBothEngines` lo verifica en ambos motores.

### 6.4 Registros dados de baja y reactivación (`/Admin/Bajas`)

*Eliminar* en cualquier CRUD es una **baja lógica**: el interceptor de auditoría cambia la fila a `estatus = 'INACTIVO'` y llena `eliminado_por` y `fecha_eliminacion`; el filtro global de EF Core la oculta de toda la app (listas, búsquedas e inicio de sesión), pero la fila sigue en la base de datos.

- **Registros dados de baja** (botón en `/Admin`) muestra cuántos registros dados de baja tiene cada tabla que el usuario puede abrir. Cada lista del CRUD y cada pantalla de *Eliminar* tienen el enlace **Ver dados de baja** de su tabla.
- **Reactivar** regresa el registro a `ACTIVO` y limpia `eliminado_por` y `fecha_eliminacion`. Queda en `auditoria_transaccion` como `UPDATE` con la descripción *Reactivación (UPDATE)* y en `auditoria_detalle_cambio` el cambio `estatus: INACTIVO → ACTIVO`. Exige el mismo permiso que el CRUD de esa tabla; las tablas con secretos (solo lectura) se pueden consultar, pero no reactivar.
- Si otro registro activo ya ocupa un valor único (por ejemplo, el mismo nombre de usuario), la reactivación se rechaza con un mensaje y no se guarda nada.

La prueba `AdminBajas_ListsAndReactivatesSoftDeletedRecords_OnBothEngines` hace el ciclo completo (baja → lista → reactivación → auditoría) en ambos motores.

### 6.5 Tablas de solo lectura y errores de la base de datos en los formularios

- **Solo lectura (9 tablas):** las 7 con secretos (credenciales, historial de credenciales, sesiones, tokens de recuperación, métodos 2FA, códigos de respaldo y dispositivos) y la bitácora de auditoría (`auditoria_transaccion` y `auditoria_detalle_cambio`). En el panel solo tienen lista y detalle: la bitácora la escribe el interceptor y nadie la puede crear, editar ni dar de baja (OWASP ASVS V7.3, permiso `AUD_CONSULTAR_BITACORA`).
- **Valores por omisión:** los formularios *Crear* traen ya llenas las columnas con `DEFAULT` del DDL (por ejemplo `moneda = 'MXN'`, `es_privada = TRUE`, `prioridad = 3`) y la fecha/hora actual en las fechas obligatorias.
- **Errores de la base:** si la base rechaza un alta o una edición (valor único repetido, regla `CHECK`, llave foránea o dato obligatorio), el formulario se vuelve a mostrar con el motivo y el nombre de la restricción, en vez de la página de error. Todos los errores de validación se listan arriba del formulario.

La prueba `AllAdminCrud_OpenCreateEditDeleteAndReactivate_OnBothEngines` recorre los 100 CRUD en ambos motores: abre la lista y el detalle, guarda la edición sin cambios y comprueba que ningún valor cambió, crea un registro, lo da de baja y lo reactiva desde `/Admin/Bajas`.

---

### 6.6 Portadas de los libros (Open Library)

- Los 20 libros de muestra usan **ISBN reales** de ediciones existentes y su portada está guardada dentro de la app, en `App/BookTracker.Web/wwwroot/portadas/{isbn13}.jpg`. `edicion.url_portada` apunta a esa ruta local (`/portadas/...`), así que las portadas se ven **sin internet** (por ejemplo, en la VLAN de la expo) y respetan la política de seguridad (`img-src 'self'`).
- Las imágenes se obtuvieron de **Open Library** (openlibrary.org) con el comando `dotnet run -- portadas-openlibrary`. Para cada libro busca la obra, revisa sus ediciones y elige una en español (o en inglés si no hay) con el mismo título, descartando otros tomos, adaptaciones, cómics, ediciones infantiles y libros para estudiantes de inglés. Escribe en `wwwroot/portadas/fuentes.json` el ISBN elegido y la página de origen; la atribución está en *Créditos*. Solo hace falta volver a correrlo si cambian los libros de muestra (no modifica la base de datos).
- Un libro sin imagen (por ejemplo, uno dado de alta en la demo) muestra una **portada generada** con su título, autor y un color fijo para ese título.
- Las portadas aparecen en el catálogo, la ficha del libro (con cada edición) y *Mi biblioteca*.

### 6.7 Imágenes adjuntas de las notas

- Las imágenes que un lector adjunta a una nota (PNG o JPG, máximo 5 MB) se guardan en `App_Data/NoteAttachments/` (fuera del repositorio) y `adjunto_nota.ruta_archivo` guarda su ruta completa.
- Los 20 adjuntos de los datos de muestra usan la ruta virtual `/vault/notas/esquema_nota_N.png`. La app la resuelve contra `App/BookTracker.Web/DatosMuestra/notas/`, donde están 20 esquemas de lectura de muestra (uno por nota, con el libro, el tipo de nota y el capítulo).
- En *Lectura y notas*, "Ver imagen adjunta" abre la imagen en otra pestaña. Si la nota es privada de otro usuario o el archivo ya no existe, la app regresa a la pantalla de lectura con un aviso en lugar de mostrar un error 404.

### 6.8 Sesiones de lectura con el cronómetro

- Sin elegir libro, *Lectura y notas* abre el mismo que el panel principal: el ciclo en curso más reciente; si no hay, el libro marcado como "Leyendo actualmente"; si tampoco, la última lectura. Al cambiar el libro en la lista se abre de inmediato.
- Un ciclo **COMPLETADO** se muestra al 100 % en el panel y en la pantalla de lectura, aunque su último registro de progreso no llegue a la última página.
- El formulario de sesión empieza vacío: el horario lo llena el cronómetro (**Terminar sesión**, o **Finalizar** en modo enfoque) o se captura a mano, y la página final siempre la escribe el lector. Si se presiona **Guardar sesión** con el cronómetro corriendo, primero se termina la sesión. Así no se guarda una sesión con datos inventados.
- No se aceptan dos sesiones del mismo lector cuyos horarios se crucen (por ejemplo, guardar dos veces la misma lectura): la app avisa con qué sesión choca.

## 7. Notas de Rendimiento y Límites de Medición (RNF de AMSI 1.1)

Las pruebas automatizadas de rendimiento (`E8QualityAndPerformanceTests`) miden los tiempos de respuesta en ambos motores después del calentamiento JIT contra los umbrales de `AMSI/1.1_Ingenieria_de_Requisitos.pdf`. Mediciones del 28 de noviembre de 2026 en el equipo de desarrollo (P95 de dos corridas independientes):

| Requisito y umbral (P95) | SQL Server 2022 | PostgreSQL 18 |
| :--- | :---: | :---: |
| Login con Argon2id (`RNF-A-15`, `<= 1500 ms`) | 1005 – 1291 ms | 1051 – 1102 ms |
| Búsqueda en catálogo con datos de muestra (`RNF-A-15`, `<= 2000 ms`) | 128 – 332 ms | 136 – 161 ms |
| Finalización de sesión de lectura (`RNF-B-01`, `<= 500 ms`) | 48 – 60 ms | 55 – 63 ms |
| Panel de estadísticas (`RNF-B-02`, `<= 3000 ms`) | 151 – 169 ms | 137 – 156 ms |

Notas de la medición:

- Cada login reserva 64 MiB para Argon2id. Dentro de la suite completa, la prueba recolecta memoria **fuera del cronómetro** antes de cada muestra, para medir solo el login y no la memoria que dejaron las pruebas anteriores.
- El proyecto de pruebas usa el recolector de memoria por defecto (Workstation GC): con Server GC los tiempos de login de la suite se disparaban por encima del umbral.
- Los permisos RBAC de un usuario se leen de la base **una sola vez por petición** (`DynamicPermissionAuthorizationHandler`), aunque la página revise varios (menú, panel, botones).
- Argon2id usa CPU y memoria a propósito. Si otro programa del equipo acapara el procesador durante la medición del login (por ejemplo, una sincronización o un IDE compilando), toda la serie se alenta; en ese caso la prueba repite la serie una vez tras 15 segundos e informa ambas.

### 7.1 Prueba de volumen: catálogo con 100,000 libros (`RNF-A-15`)

El comando `dotnet run --project App\BookTracker.Web -- perf-catalog-volume 100000` (o el paso `perf` de `App\tools\verificar-y-publicar.ps1`) crea almacenamiento **temporal y aparte** (esquema `perf_catalogo_tmp` en PostgreSQL y base `book_tracker_perf_tmp` en SQL Server), carga el esquema y los datos de muestra de FBD más 100,000 libros con su edición, mide la búsqueda del catálogo y **borra el almacenamiento temporal** al terminar. Las bases de la demostración no se tocan.

| Búsqueda (100,020 libros) | SQL Server 2022 (P95) | PostgreSQL 18 (P95) |
| :--- | :---: | :---: |
| Catálogo sin filtro (60 más recientes) | 46.2 ms | 36.0 ms |
| Texto frecuente `"a"` | 77.2 ms | 43.7 ms |
| Texto selectivo `"soledad"` (recorre los 100,000 títulos) | 611.4 ms | 251.2 ms |
| ISBN-13 exacto | 577.1 ms | 220.5 ms |

**Resultado: cumple `RNF-A-15` (`<= 2000 ms` P95) en ambos motores.** Para lograrlo, la búsqueda se hace en dos fases: primero obtiene solo los identificadores de los 60 libros que cumplen el filtro (los autores y los ISBN se resuelven antes en sus propias tablas) y después carga los datos completos únicamente de esos 60.

---

## 8. Guion de Demostración de 10 Minutos (Cesar + Gabriela)

| Tiempo | Responsable | Acción en Pantalla / Sistema | Evidencia y Rúbrica que Demuestra |
| :--- | :--- | :--- | :--- |
| **0:00 – 0:45** | **Cesar** *(previo o consola)* | Mostrar resultado de `.\App\reset-demo.ps1` ejecutado antes de iniciar (`100` tablas con paridad idéntica en PostgreSQL 18 y SQL Server 2022) y abrir la portada (`/`). | **FBD 2.4** (Multi-SGBD), **AMSI 1.1**, preparación limpia. |
| **0:45 – 2:15** | **Cesar (A1, A3, A4)** | Iniciar sesión con `cesar_deluna` en `/Security/Login`. Abrir **Mi cuenta (`/Security/TwoFactor`)**, escanear el **código QR** con Google Authenticator o Microsoft Authenticator (no recargar la página antes de activar: cada carga genera un secreto nuevo), capturar el código y **Activar 2FA**; mostrar los códigos de respaldo. Cerrar sesión, volver a entrar y validar el segundo factor en `/Security/Verify2fa`. Consultar `/Admin/CredencialUsuario`, `/Admin/SesionUsuario` y `/Admin/BitacoraAcceso`: solo hay hashes Argon2id/SHA-256, nunca texto plano. | **TLI 4.1 / 4.4** (Principio de Seguridad, cero texto claro), **AMSI S01 / D03**, **OWASP ASVS V2/V3**, **RNF-A-03 / RNF-A-04 / RNF-A-05**. |
| **2:15 – 3:30** | **Cesar (A2, A6, A7)** | Mostrar la restricción **RBAC**: con `sebastian_cruz` (`CURADOR_CATALOGO`), `/Privacy/Officer` muestra acceso denegado; con `paula_guerrero` (`LECTOR_ESTANDAR`), `/Catalog/RegisterBook` y `/Admin/SesionLectura` también (un lector no ve registros de otros usuarios). Volver a `cesar_deluna`, registrar un libro con **ISBN-13 validado** (`/Catalog/RegisterBook`) y agregarlo a `/Library` con un archivo digital (mostrando su SHA-256). | **AMSI S02 / S03 / D04 / UI-A-01 a UI-A-03**, **TLI 4.1 / 4.4** (separación de funciones, acceso ilícito), **RNF-A-08**. |
| **3:30 – 5:15** | **Gabriela (B1, B2)** | Iniciar sesión con `gabriela_deleon` (`OFICIAL_PRIVACIDAD` + `LECTOR_PREMIUM`) y entrar a **Mi lectura → Lectura y Notas (`/Reading`)**. Sus libros de muestra están en ciclo **COMPLETADO**, así que primero pulsar **Iniciar ciclo de relectura**. Luego iniciar el **cronómetro**, registrar 1 pausa y reanudar (al menos 1 minuto en total), pulsar **Terminar sesión**, escribir la página final y guardar la sesión mostrando duración neta, **PPM** y progreso recalculado. Registrar una **nota privada** (`es_privada = true`) y una cita. | **AMSI S04 / UI-B-01**, **FBD B1–B2**, **RNF-B-01 / RNF-B-09**. |
| **5:15 – 6:45** | **Gabriela (B3–B8)** | En **Mi lectura → Reseñas (`/Reviews`)** calificar por criterios con spoiler. Entrar a **Comunidad → Clubes (`/Clubs`)**, programar o confirmar asistencia a una reunión y publicar en el foro (**S05**). Abrir **Mi lectura → Estadísticas (`/Stats`)** para descargar el reporte CSV y, con la cuenta `ADMIN_SISTEMA`, mostrar la sección restringida **Q1–Q10 LINQ** equivalente al Álgebra Relacional de FBD. | **FBD 2.4 Álgebra Relacional Q1–Q10**, **AMSI S05 / UI-B-02**, **RNF-B-02 / RNF-B-05**. |
| **6:45 – 8:30** | **Cesar + Gabriela (A5, B9)** | En **Legal → Derechos ARCO (`/Privacy/Arco`)**, descargar la exportación portátil JSON/CSV con su **hash SHA-256**, crear una solicitud ARCO y resolverla con `gabriela_deleon` en **Oficial ARCO (`/Privacy/Officer`)**, verificando **anonimización + baja lógica (`INACTIVO`)** sin `DELETE` físico, además del enmascaramiento de Categoría F (`[CONTENIDO PROTEGIDO POR PRIVACIDAD]`) en `/Admin/Cita`. | **TLI 4.1 / 4.2 / 4.4** (LFPDPPP, 20 días hábiles, Categoría F), **FBD RNF-B-06 / RNF-B-07**, **AMSI D05**. |
| **8:30 – 10:00** | **Cesar (Hot-Swap)** | Entrar a **Administración → Hot-Swap (`/Admin/HotSwap`)**, mostrar la paridad estructural (`100` tablas, `432` FKs, `140` índices) y conmutar en vivo de **PostgreSQL 18** a **SQL Server 2022**. La app cierra todas las sesiones: volver a iniciar sesión y mostrar en `/Catalog` y `/Admin/Usuario` **los mismos datos de muestra** operando sobre el segundo motor sin reiniciar la aplicación. Aclarar que son dos bases independientes **sin replicación**: lo registrado durante la demo (libro nuevo, sesión, ARCO, bitácoras y auditoría) quedó solo en PostgreSQL, como advierte el propio panel. Regresar a PostgreSQL al terminar. | **FBD 2.4 Multi-SGBD / Hot-Swap**, **TLI 4.3** (portabilidad vs. licenciamiento SQL Server/PostgreSQL), **RNF-B-08**. |
