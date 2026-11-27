# Contrato de Adaptador Multi-SGBD (*Hot-Swap* SQL Server 2022 ↔ PostgreSQL 18)

Este documento define el contrato de persistencia Multi-SGBD de **Book Tracker** basado en selección dinámica de proveedor de **Entity Framework Core 10** (`UseNpgsql` / `UseSqlServer`), permitiendo conmutar en caliente (*hot-swap*) el motor de base de datos sin modificar la lógica de negocio ni las 100 entidades del modelo.

---

## 1. Arquitectura de Selección de Proveedor en EF Core 10

```text
Controladores MVC / Servicios de Dominio
                  │
                  ▼
     BookTrackerContext (EF Core 10)
     + AuditSaveChangesInterceptor
     + Filtro global estatus = 'ACTIVO'
                  │
     IOptionsMonitor<HotSwapOptions>
     (hotswap_config.json · active_engine)
        ┌─────────┴─────────┐
        ▼                   ▼
   UseNpgsql           UseSqlServer
(PostgreSQL 18)     (SQL Server 2022)
```

- **Resolución por alcance (`Scoped`):** En cada petición HTTP o ámbito de inyección de dependencias, `BookTrackerContext` lee `IOptionsMonitor<HotSwapOptions>.CurrentValue.ActiveProvider` (`active_engine`) y configura `UseNpgsql` o `UseSqlServer` junto con `AuditSaveChangesInterceptor`.
- **Sin `IDatabaseProvider` con SQL crudo:** Todo acceso de negocio utiliza **LINQ sobre `BookTrackerContext`**. Las únicas consultas directas permitidas son las de **metadatos del sistema** en `HotSwapService` para ping y verificación de paridad (`100` tablas, `432` FKs y `140` índices de negocio `idx_*` en tablas de usuario).

---

## 2. Invariantes de Paridad y Transversalidad

1. **Identificadores y modelo neutral:** Las 100 clases en `Models/`, los 1,339 campos, las 100 PKs (`id_<tabla>`), las 132 navegaciones de negocio y las 432 FKs físicas son idénticas en `dbo.*` (SQL Server 2022) y `public.*` (PostgreSQL 18), sin `HasColumnType`, `HasDefaultValueSql` ni anotaciones específicas de un solo motor.
2. **Baja lógica uniforme (`AuditSaveChangesInterceptor`):** Ningún `Remove()` emite `DELETE FROM ...`; toda eliminación se intercepta y se transforma en `UPDATE <tabla> SET estatus = 'INACTIVO', eliminado_por = @id_actor, fecha_eliminacion = @utc_now WHERE id_<tabla> = @id`. El filtro global de consulta (`estatus = 'ACTIVO'`) aplica a las 100 entidades y solo se omite con `IgnoreQueryFilters()` en flujos ARCO y auditoría legal.
3. **Auditoría y enmascaramiento:** Todo `INSERT`, `UPDATE` y `SOFT_DELETE` registra `auditoria_transaccion` y `auditoria_detalle_cambio` en UTC, enmascarando columnas secretas (`hash*`, `*token*`, `*secreto*`, `*huella*`).
4. **Política `failover_policy` (sin auto-fallback):** `auto_fallback` permanece en `false`. Todo cambio de motor ejecutado por `HotSwapService` valida previamente la disponibilidad y la paridad estructural (`100` tablas, `432` FKs, `140` índices `idx_*`) antes de actualizar `active_engine`.
5. **Bases independientes e invalidación de sesiones:** PostgreSQL 18 y SQL Server 2022 operan como **bases independientes sin replicación**; los datos escritos en un motor no se replican al otro. Al conmutar de motor, las sesiones activas (`sesion_usuario` y cookies emitidas bajo la época previa) **se invalidan automáticamente** y los usuarios deben re-autenticarse.
6. **Sesiones stateful por cookie vs. JWT (E4):** A diferencia de los diagramas iniciales de AMSI/TLI que mencionaban JWT, BookTracker utiliza **cookie cifrada stateful** (`BookTracker.Session`, `HttpOnly`, `Secure`, `SameSite=Strict`) respaldada por la tabla `sesion_usuario` (almacenando únicamente el hash SHA-256 de 64 caracteres hex del token de sesión, nunca el token en texto plano) y validada en cada petición mediante `OnValidatePrincipal` (`bt:hotswap_epoch` + vigencia/revocación en `sesion_usuario`), permitiendo revocación inmediata en logout, cambio de contraseña o conmutación hot-swap.
