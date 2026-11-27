# Manual de Instalación, Despliegue y Matriz RBAC — Book Tracker (E9)

> **Proyecto Integrador V Semestre:** *Book Tracker*  
> **Autores:** Cesar Alexis De Luna Jiménez (Estudiante A · Submódulos A1–A9) & Gabriela Natalia De León Alvarez (Estudiante B · Submódulos B1–B9)

---

## 1. Matriz Oficial de Control de Acceso (RBAC)

Definida con base en la jerarquía de actores de `AMSI/diagramas/mmd/D00_Jerarquia_Actores.mmd` y el principio de separación de funciones de `TLI`:

- **ADMIN_SISTEMA**: Gobierno técnico completo del sistema (20/20 permisos).
- **OFICIAL_PRIVACIDAD**: Exclusivamente cumplimiento LFPDPPP (`ARCO_RESOLVER`, `ARCO_VER_CONSENTIMIENTOS`) y consulta de bitácoras (`AUD_CONSULTAR_BITACORA`). No gestiona catálogo, usuarios ni clubes.
- **MODERADOR_CLUB**: Lectura y comunidad + moderación (`CLU_MODERAR_FORO`), sin permisos administrativos de seguridad, privacidad o bitácora global.
- **CURADOR_CATALOGO**: Lectura y curaduría bibliográfica (`CAT_CREAR_LIBRO`, `CAT_EDITAR_LIBRO`, `CAT_GESTION_AUTORES`), **sin `ARCO_RESOLVER`** ni permisos de seguridad/bitácora.
- **LECTOR_PREMIUM**: Lectura completa + alta de libros al catálogo (`CAT_CREAR_LIBRO`) e importación CSV (`BIB_IMPORTAR_CSV`). *(Nota operativa: la cuenta demo `gabriela_deleon` posee el rol principal `OFICIAL_PRIVACIDAD` más el segundo rol `LECTOR_PREMIUM` en `usuario_rol` para demostración de los módulos de lectura.)*
- **LECTOR_ESTANDAR**: Lectura personal, biblioteca básica, reseñas, metas, logros y creación de clubes; sin `CAT_CREAR_LIBRO`, `BIB_IMPORTAR_CSV` ni permisos administrativos.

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

---

## 2. Comandos CLI Obligatorios tras Recrear Bases con Scripts DML

Si se recrean las bases de datos ejecutando los scripts `01_ddl` y `02_dml` de `FBD/scripts/`, ejecute ambos comandos sobre ambos motores para inicializar contraseñas demo y sincronizar la matriz RBAC oficial:

```powershell
$env:BT_DEMO_PASSWORD = "<CONTRASEÑA_DEMO>"
dotnet run --project App\BookTracker.Web -- seed-demo-passwords
dotnet run --project App\BookTracker.Web -- verify-demo-logins
dotnet run --project App\BookTracker.Web -- seed-rbac-permissions
```
