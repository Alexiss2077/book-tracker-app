# Capítulo V: Implementación Multi-SGBD y Comparativa Técnica

El esquema de 100 tablas diseñado en el Capítulo III se implementó en dos motores: **Microsoft SQL Server 2022** (comercial) y **PostgreSQL 18** (software libre). Ambos se crean con scripts propios de cada dialecto, guardan exactamente la misma estructura y los mismos datos de muestra, y la aplicación web *Book Tracker* puede trabajar sobre cualquiera de los dos y cambiar de uno a otro en vivo (*hot-swap*).

| Artefacto | Microsoft SQL Server 2022 (`dbo`) | PostgreSQL 18 (`public`) |
|---|---|---|
| 01 · DDL (estructura) | `01_ddl_book_tracker_sqlserver.sql` (2,796 líneas) | `01_ddl_book_tracker_postgresql.sql` (2,688 líneas) |
| 02 · DML (datos de muestra) | `02_dml_datos_muestra_sqlserver.sql` (1,854 filas) | `02_dml_datos_muestra_postgresql.sql` (1,854 filas) |
| 03 · 10 consultas de álgebra relacional | `03_consultas_algebra_relacional_sqlserver.sql` | `03_consultas_algebra_relacional_postgresql.sql` |
| 04 · Pruebas de integridad y criptografía | `04_pruebas_criptografia_y_verificacion_sqlserver.sql` | `04_pruebas_criptografia_y_verificacion_postgresql.sql` |

Los scripts completos están en `FBD/scripts/` y se adjuntan a este documento en el Anexo A.

## 5.1 Implementación en Microsoft SQL Server

El script `01` crea la base `book_tracker` y las 100 tablas en el esquema `dbo`, en el orden de dependencias de sus llaves foráneas y con el autor y el submódulo de cada tabla en un comentario. Sus elementos son:

| Elemento | Cantidad | Implementación en T-SQL |
|---|---|---|
| Tablas | 100 | `CREATE TABLE dbo.<tabla>` con lotes separados por `GO` |
| Llaves primarias | 100 | `BIGINT IDENTITY(1,1)` con nombre `pk_<tabla>` |
| Llaves foráneas | 432 | 132 de negocio + 300 de auditoría (`creado_por`, `modificado_por` y `eliminado_por` → `usuario`), todas `ON DELETE NO ACTION ON UPDATE NO ACTION` |
| Restricciones `CHECK` | 173 | Dominios de estatus, rangos, formatos de correo, ISBN, moneda y longitud mínima de *hashes* (`LEN(hash_contrasena) >= 60`) |
| Índices de negocio | 140 | `CREATE INDEX idx_<tabla>_<campo>` sobre llaves foráneas y columnas de búsqueda |

**Tipos de datos.** Texto Unicode en `NVARCHAR(n)` y `NVARCHAR(MAX)`; códigos ASCII (ISBN, *hashes* hexadecimales, estatus) en `VARCHAR(n)`; fechas en UTC con `DATETIME2(0)` y valor por defecto `SYSUTCDATETIME()`; booleanos en `BIT`; importes y promedios en `DECIMAL(p,s)`.

```sql
CREATE TABLE dbo.usuario (
    id_usuario BIGINT IDENTITY(1,1) NOT NULL,
    nombre_usuario NVARCHAR(80) NOT NULL,
    correo NVARCHAR(150) NOT NULL,
    correo_confirmado BIT NOT NULL DEFAULT 0,
    ultimo_acceso DATETIME2(0) NULL,
    -- ... columnas de EntidadBase (descripcion, creado_por, fecha_creacion, ... estatus)
    CONSTRAINT pk_usuario PRIMARY KEY (id_usuario),
    CONSTRAINT uq_usuario_correo UNIQUE (correo),
    CONSTRAINT ck_usuario_c1_correo CHECK (correo LIKE '%@%.%'),
    CONSTRAINT ck_usuario_estatus CHECK (estatus IN ('ACTIVO','INACTIVO'))
);
```

**Datos de muestra (DML).** El script `02` inserta 1,854 filas: al menos 20 en cada una de las 86 tablas que lo admiten y 6 en los 14 catálogos cerrados. Usa `SET IDENTITY_INSERT dbo.<tabla> ON/OFF` para conservar identificadores iguales a los de PostgreSQL, prefija con `N'...'` los textos con acentos y guarda las contraseñas solo como cadenas Argon2id o bcrypt (sección 5.4).

**Por qué `NO ACTION` en todas las FK.** SQL Server rechaza (error 1785) un esquema con varios caminos de borrado en cascada hacia la misma tabla, y cada tabla tiene tres FK de auditoría hacia `usuario`. Como el proyecto prohíbe el borrado físico (toda baja es lógica: `estatus = 'INACTIVO'`), las cascadas no se necesitan y la misma regla se aplica en ambos motores.

## 5.2 Implementación en SGBD de software libre (PostgreSQL)

El script `01` de PostgreSQL crea las mismas 100 tablas en el esquema `public` con los mismos nombres de tabla, columna y restricción. Las cifras son idénticas: **100 tablas, 100 PK, 432 FK, 173 `CHECK` y 140 índices `idx_*`**.

```sql
CREATE TABLE usuario (
    id_usuario BIGINT GENERATED ALWAYS AS IDENTITY NOT NULL,
    nombre_usuario VARCHAR(80) NOT NULL,
    correo VARCHAR(150) NOT NULL,
    correo_confirmado BOOLEAN NOT NULL DEFAULT FALSE,
    ultimo_acceso TIMESTAMPTZ NULL,
    -- ... columnas de EntidadBase
    CONSTRAINT pk_usuario PRIMARY KEY (id_usuario),
    CONSTRAINT uq_usuario_correo UNIQUE (correo),
    CONSTRAINT ck_usuario_c1_correo CHECK (correo LIKE '%@%.%'),
    CONSTRAINT ck_usuario_estatus CHECK (estatus IN ('ACTIVO','INACTIVO'))
);
```

- **Llaves autoincrementales:** `GENERATED ALWAYS AS IDENTITY` (estándar SQL:2003) en lugar de `SERIAL`, porque impide que se escriba un identificador por error sin pedirlo explícitamente.
- **Carga con identificadores fijos:** el DML usa `OVERRIDING SYSTEM VALUE` y al final sincroniza las 100 secuencias con `setval()` dentro de un bloque `DO $$ ... $$`, para que el siguiente registro continúe donde terminan los datos de muestra.
- **Texto:** `VARCHAR(n)` y `TEXT` en UTF-8 nativo, sin prefijo `N`.
- **Fechas:** `TIMESTAMPTZ` con `CURRENT_TIMESTAMP`; la aplicación trabaja siempre en UTC.
- **Criptografía en el motor:** la extensión `pgcrypto` (`crypt`, `gen_salt('bf', 12)` y `digest`) se usa en las pruebas del script `04`.

## 5.3 Dictamen de compatibilidad y reporte comparativo de sintaxis SQL

### 5.3.1 Equivalencia de tipos de datos

| Dominio lógico | SQL Server 2022 | PostgreSQL 18 | Observación |
|---|---|---|---|
| Llave primaria autoincremental | `BIGINT IDENTITY(1,1)` | `BIGINT GENERATED ALWAYS AS IDENTITY` | Mismo rango de 64 bits |
| Entero / FK | `INT` / `BIGINT` | `INTEGER` / `BIGINT` | Equivalencia directa |
| Decimal exacto | `DECIMAL(p,s)` | `NUMERIC(p,s)` | Misma precisión y escala |
| Texto Unicode | `NVARCHAR(n)` | `VARCHAR(n)` | PostgreSQL usa UTF-8 en `VARCHAR`; SQL Server necesita `NVARCHAR` y `N'...'` |
| Texto largo | `NVARCHAR(MAX)` | `TEXT` | Sinopsis, reseñas, avisos legales |
| Booleano | `BIT` (`0`/`1`) | `BOOLEAN` (`FALSE`/`TRUE`) | En SQL: `= 1` frente a `= TRUE` |
| Fecha y hora UTC | `DATETIME2(0)` + `SYSUTCDATETIME()` | `TIMESTAMPTZ` + `CURRENT_TIMESTAMP` | La aplicación convierte todo a UTC |
| Fecha / hora | `DATE` / `TIME(0)` | `DATE` / `TIME(0)` | Idénticos |

### 5.3.2 Diferencias de sintaxis DDL y DML

| Aspecto | SQL Server 2022 (T-SQL) | PostgreSQL 18 | Solución aplicada |
|---|---|---|---|
| Separador de lotes | `GO` | `;` | Un juego de scripts por motor |
| Esquema | `dbo.<tabla>` | `public` con `SET search_path` | Prefijo explícito en SQL Server |
| Longitud en `CHECK` | `LEN(x)` | `CHAR_LENGTH(x)` | Traducción en el DDL de PostgreSQL |
| Inserción con ID explícito | `SET IDENTITY_INSERT ... ON` | `OVERRIDING SYSTEM VALUE` + `setval()` | Mismos ID en ambos motores |
| Texto con acentos | `N'texto'` | `'texto'` | Prefijo solo en columnas `NVARCHAR` |
| Cascadas múltiples hacia `usuario` | Error 1785 | Permitidas | `NO ACTION` en las 432 FK (baja lógica) |
| Funciones de *hash* | `HASHBYTES('SHA2_256', ...)` | `pgcrypto`: `digest`, `crypt` | Las contraseñas las calcula la aplicación (Argon2id) |
| Paginación | `OFFSET ... FETCH NEXT` | `LIMIT ... OFFSET` | La aplicación usa LINQ (`Skip`/`Take`) y EF Core genera la sintaxis de cada motor |
| Concatenación | `CONCAT()` / `+` | `CONCAT()` / `\|\|` | Las consultas que unen textos usan `CONCAT()` en ambos |

### 5.3.3 Dictamen

1. **Portabilidad estructural: completa.** Los dos esquemas tienen los mismos 100 nombres de tabla, 1,339 columnas, 432 FK, 173 `CHECK` y 140 índices. La verificación automática de la aplicación (`verify-100-tables`) compara el conteo de filas de las 100 tablas en los dos motores y reporta **0 diferencias**.
2. **Portabilidad de consultas: completa en la aplicación.** Toda la lógica de negocio usa LINQ sobre Entity Framework Core 10; el mismo código genera el SQL de cada motor. Las 10 consultas de álgebra relacional (Q1–Q10) tienen versión SQL para cada dialecto (script `03`) y versión LINQ en la aplicación, y una prueba automatizada comprueba que devuelven los mismos conteos en ambos motores.
3. **Diferencias que sí requieren atención:** el manejo de identificadores explícitos al cargar datos, las funciones de longitud y el prefijo Unicode. Todas quedaron resueltas en los scripts.
4. **Recomendación:** PostgreSQL 18 es el motor activo por defecto, porque no tiene costo de licencia y en la prueba de volumen respondió más rápido (sección 5.4.3). SQL Server 2022 queda como motor alterno para una organización que ya tenga esa licencia (análisis jurídico en la sección 6.5).

### 5.3.4 Arquitectura *hot-swap*

![Arquitectura hot-swap](../diagramas/png/MT01_HotSwap_EFCore.png)

La aplicación lee el motor activo (`active_engine`) del archivo `hotswap_config.json` en cada petición, mediante `IOptionsMonitor`, y configura el contexto de datos con `UseNpgsql` o `UseSqlServer`. Como las 100 clases del modelo no tienen nada propio de un motor, el cambio no requiere reiniciar ni recompilar.

| Regla | Implementación |
|---|---|
| Verificación previa | Antes de cambiar, `HotSwapService` comprueba que el motor destino responda y que tenga 100 tablas, 432 FK y 140 índices. Si falla, no cambia. |
| Sin cambio automático | `failover_policy.auto_fallback = false`: el cambio siempre lo decide un administrador desde `/Admin/HotSwap`. |
| Bases independientes | No hay replicación: lo que se registra en un motor no aparece en el otro. El panel lo advierte en pantalla. |
| Sesiones | Al cambiar de motor se invalidan todas las sesiones y los usuarios deben volver a iniciar sesión. |
| Auditoría | Cada cambio queda en `auditoria_transaccion`. |

## 5.4 Pruebas funcionales de persistencia de credenciales criptográficas

### 5.4.1 Formato de las credenciales almacenadas

| Dato | Tabla y columna | Cómo se guarda |
|---|---|---|
| Contraseña | `credencial_usuario.hash_contrasena` | Argon2id en formato PHC (`$argon2id$v=19$m=65536,t=3,p=4$...`) o bcrypt con costo 12 (`$2b$12$...`, 60 caracteres). Las bcrypt se convierten a Argon2id en el siguiente inicio de sesión correcto. |
| Contraseñas anteriores | `historial_credencial.hash_contrasena` | Mismo formato; impide reutilizarlas. |
| Token de sesión | `sesion_usuario.hash_token` | Solo el SHA-256 (64 caracteres hexadecimales) de un token aleatorio de 256 bits; el token viaja en una cookie `HttpOnly`, `Secure` y `SameSite=Strict`. |
| Token de recuperación | `token_recuperacion.hash_token` | SHA-256, de un solo uso y con vencimiento. |
| Secreto TOTP (2FA) | `metodo_2fa.secreto_cifrado` | Cifrado con AES-256-GCM; la llave está fuera de la base, en un secreto del servidor. |
| Códigos de respaldo 2FA | `codigo_respaldo_2fa.hash_codigo` | SHA-256, de un solo uso. |

### 5.4.2 Script 04 en ambos motores

| # | Verificación | Resultado esperado |
|---|---|---|
| 1 | Magnitud del esquema | 100 tablas, 432 FK y 140 índices de negocio |
| 2 | Filas por tabla | Ninguna tabla vacía |
| 3 | Credenciales | Cada fila con algoritmo `argon2id` o `bcrypt`, costo ≥ 12, longitud ≥ 60 y prefijo `$argon2id$` o `$2b$12$`; si no, el dictamen dice `ALERTA: HASH DEBIL O TEXTO PLANO` |
| 4 | Historial, sesiones y tokens | Solo *hashes* de longitud y formato válidos |
| 5 | Prueba viva de *hashing* dentro de una transacción que se revierte (`ROLLBACK`) | SQL Server: SHA-256 con sal aleatoria (`HASHBYTES`). PostgreSQL: bcrypt costo 12 con `pgcrypto` que acepta la clave correcta y rechaza una incorrecta |

### 5.4.3 Pruebas automatizadas de la aplicación

La solución `App/BookTracker.sln` incluye **62 pruebas xUnit** con `WebApplicationFactory` que se ejecutan contra **PostgreSQL 18 y SQL Server 2022**. Resultado de la última ejecución completa (28 de noviembre de 2026): **62 superadas, 0 con error**, y `dotnet list package --vulnerable` sin paquetes vulnerables.

| Prueba (archivo `E4SecurityTests`, `E2CoreAndHotSwapTests`, `E8QualityAndPerformanceTests`) | Qué comprueba |
|---|---|
| `CryptoService_EnforcesArgon2idParams_RehashesBcrypt_AndEncryptsTotpAesGcm` | Parámetros de Argon2id, conversión de bcrypt a Argon2id y cifrado AES-256-GCM del secreto TOTP |
| `Register_RequiresClickwrap_EnforcesPolicy_AndPersistsConsentAndCredencial` | El registro exige aceptar el aviso de privacidad, aplica la política de contraseñas y guarda consentimiento y credencial en la misma transacción |
| `Login_AntiEnumeration_BcryptRehash_Lockout5Failures_CookieFlags_AndLogout` | Misma respuesta para usuario inexistente y contraseña errónea, bloqueo tras 5 fallos y atributos de la cookie |
| `TwoFactor_TotpAndSingleUseBackupCodes_CompleteAuthenticationFlow` | Segundo factor TOTP y códigos de respaldo de un solo uso |
| `PasswordRecovery_StoresSha256Token_BlocksReuse_AndInvalidatesSessions` | El token de recuperación solo existe como SHA-256 y no se puede reutilizar |
| `Interceptor_SoftDeletesWithoutSqlDelete_WritesAudit_AndMasksSecrets` | Ninguna eliminación genera `DELETE`; la auditoría oculta columnas secretas |
| `SameLinqQueries_ReturnIdenticalCounts_OnPostgresAndSqlServer` | Las mismas consultas LINQ devuelven los mismos conteos en ambos motores |
| `HotSwapService_VerifiesParity_AndSwitchesProviderPerScope` | El cambio de motor verifica paridad y aplica el nuevo proveedor |
| `OwaspAsvs_SecurityHeaders_Cookies_Antiforgery_And_ZeroSecretsInLogs_Verified` | Encabezados de seguridad, cookies, antifalsificación y ausencia de secretos en los registros |

**Rendimiento frente a los RNF de AMSI** (P95 de dos corridas, equipo de desarrollo):

| Requisito y umbral (P95) | SQL Server 2022 | PostgreSQL 18 |
|---|---|---|
| `RNF-A-15` Login con Argon2id (≤ 1500 ms) | 1005 – 1291 ms | 1051 – 1102 ms |
| `RNF-A-15` Búsqueda en catálogo con 100,020 libros (≤ 2000 ms) | 46 – 611 ms | 36 – 251 ms |
| `RNF-B-01` Finalizar sesión de lectura (≤ 500 ms) | 48 – 60 ms | 55 – 63 ms |
| `RNF-B-02` Panel de estadísticas (≤ 3000 ms) | 151 – 169 ms | 137 – 156 ms |

El login tarda alrededor de un segundo a propósito: cada verificación de Argon2id reserva 64 MiB de memoria y hace 3 pasadas, lo que vuelve muy costoso un ataque de fuerza bruta.

**Paridad tras la carga de demostración.** El procedimiento `App/reset-demo.ps1` recrea ambos motores desde los scripts `01` y `02`, siembra las contraseñas de demostración en Argon2id (la contraseña se toma de una variable de entorno y nunca se guarda en el repositorio), aplica la matriz oficial de roles y permisos y compara las 100 tablas: **2,333 filas idénticas en PostgreSQL 18 y SQL Server 2022, 0 diferencias**, con inicio de sesión verificado en ambos motores.

### 5.4.4 Evidencia de la aplicación en funcionamiento

Capturas de la aplicación ejecutándose sobre PostgreSQL 18 con los datos de muestra, en la sesión del administrador `cesar_deluna` (29 de noviembre de 2026).

<div class="capturas">

<figure><img src="../capturas/01_Panel_principal.jpg"><figcaption><b>Figura 5.1.</b> Panel principal: lectura en curso, racha, meta activa y totales del lector.</figcaption></figure>

<figure><img src="../capturas/02_Catalogo.jpg"><figcaption><b>Figura 5.2.</b> Catálogo bibliográfico con búsqueda por título, autor o ISBN y filtros.</figcaption></figure>

<figure><img src="../capturas/03_Mi_biblioteca.jpg"><figcaption><b>Figura 5.3.</b> Biblioteca personal: ejemplares, estados de lectura, estantes y colecciones.</figcaption></figure>

<figure><img src="../capturas/04_Lectura_cronometro.jpg"><figcaption><b>Figura 5.4.</b> Sesión de lectura con cronómetro, progreso y notas privadas (S04).</figcaption></figure>

<figure><img src="../capturas/05_Estadisticas.jpg"><figcaption><b>Figura 5.5.</b> Estadísticas, reportes y sincronización (B7 y B9).</figcaption></figure>

<figure><img src="../capturas/06_Derechos_ARCO.jpg"><figcaption><b>Figura 5.6.</b> Portal ARCO: exportación portable con huella SHA-256.</figcaption></figure>

<figure><img src="../capturas/07_HotSwap_MultiSGBD.jpg"><figcaption><b>Figura 5.7.</b> Panel <i>hot-swap</i>: ambos motores conectados con 100 tablas, 432 FK y 140 índices.</figcaption></figure>

<figure><img src="../capturas/08_Credenciales_Argon2id.jpg"><figcaption><b>Figura 5.8.</b> Credenciales: solo algoritmo (Argon2id) y costo; el <i>hash</i> nunca se muestra.</figcaption></figure>

<figure><img src="../capturas/09_Bitacora_de_acceso.jpg"><figcaption><b>Figura 5.9.</b> Bitácora de acceso con correo intentado, IP de origen y resultado.</figcaption></figure>

</div>
