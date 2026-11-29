# Anexo A — Scripts Ejecutables SQL

Los scripts de la base de datos se entregan en dos versiones, una por motor, en la carpeta `FBD/scripts/` del repositorio. **Están adjuntos a este PDF**: en el lector de PDF, abrir el panel de archivos adjuntos (en Adobe Acrobat, el ícono del clip) para guardarlos. La huella SHA-256 permite comprobar que el archivo adjunto es idéntico al del repositorio.

<!-- TABLA_ANEXO_A -->

## Orden de ejecución

| Paso | SQL Server 2022 (`sqlcmd`) | PostgreSQL 18 (`psql`) |
|---|---|---|
| 1. Estructura | `sqlcmd -S localhost -E -C -b -f 65001 -i 01_ddl_book_tracker_sqlserver.sql` | `psql -d book_tracker -v ON_ERROR_STOP=1 -f 01_ddl_book_tracker_postgresql.sql` |
| 2. Datos de muestra | `sqlcmd -S localhost -d book_tracker -E -C -b -f 65001 -i 02_dml_datos_muestra_sqlserver.sql` | `psql -d book_tracker -v ON_ERROR_STOP=1 -f 02_dml_datos_muestra_postgresql.sql` |
| 3. Consultas Q1–Q10 | `... -i 03_consultas_algebra_relacional_sqlserver.sql` | `... -f 03_consultas_algebra_relacional_postgresql.sql` |
| 4. Verificación | `... -i 04_pruebas_criptografia_y_verificacion_sqlserver.sql` | `... -f 04_pruebas_criptografia_y_verificacion_postgresql.sql` |

El script `01` de SQL Server crea la base `book_tracker`. En PostgreSQL la base debe existir antes (`CREATE DATABASE book_tracker;`); el script `01` activa la extensión `pgcrypto`, que usa el script `04`. El procedimiento completo para ambos motores, incluidas las contraseñas de demostración, se describe en el Anexo C (sección 3) y lo automatiza `App/reset-demo.ps1`.

## Extracto del script DDL (tabla 001, `usuario`)

```sql
-- Tabla 001 [A1] | Autor: Cesar Alexis De Luna Jiménez (Estudiante A)
CREATE TABLE dbo.usuario (
    id_usuario BIGINT IDENTITY(1,1) NOT NULL,
    nombre_usuario NVARCHAR(80) NOT NULL,
    correo NVARCHAR(150) NOT NULL,
    correo_confirmado BIT NOT NULL DEFAULT 0,
    ultimo_acceso DATETIME2(0) NULL,
    descripcion NVARCHAR(255) NULL,
    creado_por BIGINT NULL,
    fecha_creacion DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
    modificado_por BIGINT NULL,
    fecha_modificacion DATETIME2(0) NULL,
    eliminado_por BIGINT NULL,
    fecha_eliminacion DATETIME2(0) NULL,
    estatus VARCHAR(15) NOT NULL DEFAULT 'ACTIVO',
    CONSTRAINT pk_usuario PRIMARY KEY (id_usuario),
    CONSTRAINT uq_usuario_nombre_usuario UNIQUE (nombre_usuario),
    CONSTRAINT uq_usuario_correo UNIQUE (correo),
    CONSTRAINT ck_usuario_c1_correo CHECK (correo LIKE '%@%.%'),
    CONSTRAINT ck_usuario_estatus CHECK (estatus IN ('ACTIVO','INACTIVO'))
);
GO
```
