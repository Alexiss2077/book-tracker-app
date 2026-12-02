# Aplicación Web — *Book Tracker* (`.NET 10`)

Implementación web integral de **Book Tracker** en **C# / .NET 10 (ASP.NET Core MVC + Entity Framework Core 10)** sobre el esquema relacional de **100 tablas normalizadas en BCNF**, con soporte **Hot-Swap** en tiempo de ejecución entre **PostgreSQL 18** y **Microsoft SQL Server 2022**.

> Para la guía detallada de requisitos, configuración de secretos, matriz RBAC, *Hot-Swap* y guion de demostración, consulta el documento completo: **[MANUAL_INSTALACION_Y_DEMO.md](./MANUAL_INSTALACION_Y_DEMO.md)**.

---

## Estructura del Directorio

| Elemento | Descripción |
| :--- | :--- |
| [`BookTracker.sln`](./BookTracker.sln) | Solución principal de .NET / Visual Studio. |
| [`BookTracker.Web/`](./BookTracker.Web/) | Aplicación ASP.NET Core MVC con vistas Razor: seguridad (`Argon2id` / `bcrypt`, `TOTP AES-256-GCM`, cookie `HttpOnly; Secure; SameSite=Strict`), privacidad/ARCO, catálogo ISBN-13, biblioteca e importación CSV, cronómetro de lectura, clubes/comunidad, estadísticas LINQ (`Q1`–`Q10`), panel administrativo de las 100 entidades (`/Admin/<Entidad>`) y conmutador `/Admin/HotSwap`. |
| [`BookTracker.Tests/`](./BookTracker.Tests/) | Suite de **62 pruebas** xUnit / `WebApplicationFactory` organizadas por etapa (`E1` a `E8`): scaffold de modelo, paridad Multi-SGBD y *Hot-Swap*, CRUD administrativo, seguridad/2FA, privacidad/ARCO, catálogo/biblioteca, lectura/hábitos/comunidad/`Q1`–`Q10` y pruebas de calidad/rendimiento. |
| [`reset-demo.ps1`](./reset-demo.ps1) | Script de reinicio limpio pre-demo: recrea ambas bases desde los scripts `01_ddl` y `02_dml` de `FBD/scripts/`, siembra contraseñas demo (`BT_DEMO_PASSWORD`) y la matriz RBAC oficial, y valida la paridad en las 100 tablas. |
| [`tools/`](./tools/) | Utilidades PowerShell de apoyo para scaffolding CRUD y verificación (`postscaffold.ps1`, `scaffold-crud.ps1`, `verificar-y-publicar.ps1`) y para usar esta PC como servidor del laboratorio físico (`servidor-laboratorio.ps1` con `laboratorio-preparar/iniciar/estado/revertir.cmd`; ver [RC/laboratorio_fisico](../RC/laboratorio_fisico/README.md)). |
| [`global.json`](./global.json) | Fija la versión del SDK de .NET utilizada por la solución. |
| [`MANUAL_INSTALACION_Y_DEMO.md`](./MANUAL_INSTALACION_Y_DEMO.md) | Anexo C oficial con instrucciones paso a paso de instalación, puesta a punto y demostración. |

---

## Arranque Rápido Local

1. **Configurar secretos locales** (`dotnet user-secrets`) para `ConnectionStrings:Postgres`, `ConnectionStrings:SqlServer` y `Security:TotpKey` siguiendo la [Sección 2 del Manual](./MANUAL_INSTALACION_Y_DEMO.md#2-configuración-de-secretos-dotnet-user-secrets).

2. **Recrear bases de datos y sembrar datos demo** (desde la raíz del repositorio):
   ```powershell
   $env:BT_DEMO_PASSWORD = "<CONTRASEÑA_DEMO>"
   powershell -ExecutionPolicy Bypass -File .\App\reset-demo.ps1
   ```

3. **Ejecutar la suite de pruebas y levantar la aplicación:**
   ```powershell
   dotnet test App\BookTracker.sln
   dotnet run --project App\BookTracker.Web
   ```
