using System.Data.Common;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace BookTracker.Web.Services;

/// <summary>
/// Prueba de volumen de RNF-A-15 (búsqueda en catálogo con 100,000 libros).
/// Trabaja SIEMPRE en almacenamiento temporal y aislado, que se borra al terminar:
/// - SQL Server: base de datos aparte <see cref="SsDatabase"/> (nunca book_tracker).
/// - PostgreSQL: esquema aparte <see cref="PgSchema"/> dentro de la base, nunca el esquema public.
/// El esquema se crea con los scripts oficiales 01 (DDL) y 02 (DML) de FBD y luego se agregan los libros de la carga.
/// </summary>
public static class PerfCatalogVolume
{
    public const string PgSchema = "perf_catalogo_tmp";
    public const string SsDatabase = "book_tracker_perf_tmp";
    private const string LoadNote = "Carga de volumen RNF-A-15";

    public static string FindScriptsDir(string contentRoot)
    {
        var dir = new DirectoryInfo(contentRoot);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "FBD", "scripts");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("No se encontró la carpeta FBD/scripts.");
    }

    public static async Task<string> PreparePostgresAsync(string baseConn, string contentRoot, int volume)
    {
        var scripts = FindScriptsDir(contentRoot);
        string Adapt(string sql) => string.Join('\n', sql
                .Replace("SET search_path TO public;", $"SET search_path TO {PgSchema}, public;")
                .Replace("table_schema = 'public'", $"table_schema = '{PgSchema}'")
                .Replace("SET client_encoding = 'UTF8';", string.Empty)
                .Split('\n')
                .Where(l => l.Trim() is not ("BEGIN;" or "COMMIT;")));

        await using (var conn = new NpgsqlConnection(baseConn))
        {
            await conn.OpenAsync();
            await ExecAsync(conn, $"DROP SCHEMA IF EXISTS {PgSchema} CASCADE; CREATE SCHEMA {PgSchema};");
            await ExecAsync(conn, Adapt(await File.ReadAllTextAsync(Path.Combine(scripts, "postgresql", "01_ddl_book_tracker_postgresql.sql"))), 900);
            await ExecAsync(conn, Adapt(await File.ReadAllTextAsync(Path.Combine(scripts, "postgresql", "02_dml_datos_muestra_postgresql.sql"))), 900);

            // Barrera de seguridad: las 100 tablas deben existir en el esquema temporal antes de la carga masiva
            await using (var check = conn.CreateCommand())
            {
                check.CommandText = $"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = '{PgSchema}' AND table_type = 'BASE TABLE';";
                var tables = Convert.ToInt32(await check.ExecuteScalarAsync());
                if (tables != 100)
                {
                    throw new InvalidOperationException($"Seguridad: el esquema temporal tiene {tables} tablas (se esperaban 100). Se detiene la prueba de volumen.");
                }
            }
            await ExecAsync(conn, $"SET search_path TO {PgSchema}, public;\n" + PostgresBulkSql(volume), 1800);
            await ExecAsync(conn, $"SET search_path TO {PgSchema}, public; ANALYZE libro; ANALYZE edicion; ANALYZE libro_autor; ANALYZE libro_genero;", 900);
        }

        return new NpgsqlConnectionStringBuilder(baseConn) { SearchPath = $"{PgSchema},public" }.ConnectionString;
    }

    public static async Task<string> PrepareSqlServerAsync(string baseConn, string contentRoot, int volume)
    {
        var scripts = FindScriptsDir(contentRoot);
        var master = new SqlConnectionStringBuilder(baseConn) { InitialCatalog = "master" }.ConnectionString;
        await using (var conn = new SqlConnection(master))
        {
            await conn.OpenAsync();
            await ExecAsync(conn, DropSqlServerDatabaseSql() + $" CREATE DATABASE [{SsDatabase}];", 300);
        }

        var perf = new SqlConnectionStringBuilder(baseConn) { InitialCatalog = SsDatabase }.ConnectionString;
        await using (var conn = new SqlConnection(perf))
        {
            await conn.OpenAsync();
            foreach (var file in new[] { "01_ddl_book_tracker_sqlserver.sql", "02_dml_datos_muestra_sqlserver.sql" })
            {
                var sql = await File.ReadAllTextAsync(Path.Combine(scripts, "sqlserver", file));
                foreach (var batch in SplitSqlServerBatches(sql))
                {
                    await EnsureSqlServerTempDatabaseAsync(conn);
                    await ExecAsync(conn, batch, 900);
                }
            }
            await EnsureSqlServerTempDatabaseAsync(conn);
            await ExecAsync(conn, SqlServerBulkSql(volume), 1800);
            await ExecAsync(conn, "UPDATE STATISTICS dbo.libro; UPDATE STATISTICS dbo.edicion; UPDATE STATISTICS dbo.libro_autor; UPDATE STATISTICS dbo.libro_genero;", 900);
        }
        return perf;
    }

    public static async Task CleanupAsync(string connKey, string baseConn)
    {
        try
        {
            if (connKey == "Postgres")
            {
                NpgsqlConnection.ClearAllPools();
                await using var conn = new NpgsqlConnection(baseConn);
                await conn.OpenAsync();
                await ExecAsync(conn, $"DROP SCHEMA IF EXISTS {PgSchema} CASCADE;", 600);
            }
            else
            {
                SqlConnection.ClearAllPools();
                var master = new SqlConnectionStringBuilder(baseConn) { InitialCatalog = "master" }.ConnectionString;
                await using var conn = new SqlConnection(master);
                await conn.OpenAsync();
                await ExecAsync(conn, DropSqlServerDatabaseSql(), 600);
            }
            Console.WriteLine($"[{connKey}] Almacenamiento temporal eliminado.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{connKey}] AVISO: no se pudo eliminar el almacenamiento temporal: {ex.Message}");
        }
    }

    public static async Task<(double Avg, double P95, double Max)> MeasureAsync(Func<Task> action, int warmup = 3, int samples = 20)
    {
        for (var i = 0; i < warmup; i++)
        {
            await action();
        }

        var times = new List<double>(samples);
        for (var i = 0; i < samples; i++)
        {
            var sw = Stopwatch.StartNew();
            await action();
            sw.Stop();
            times.Add(sw.Elapsed.TotalMilliseconds);
        }

        times.Sort();
        var p95 = times[(int)Math.Ceiling(0.95 * times.Count) - 1];
        return (times.Average(), p95, times[^1]);
    }

    private static string DropSqlServerDatabaseSql() =>
        $"IF DB_ID(N'{SsDatabase}') IS NOT NULL BEGIN ALTER DATABASE [{SsDatabase}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{SsDatabase}]; END;";

    /// <summary>
    /// Divide el script en lotes (GO) y quita todo lo que cambiaría de base: CREATE DATABASE y cualquier USE,
    /// aunque venga acompañado de comentarios. La conexión ya apunta a la base temporal.
    /// </summary>
    private static IEnumerable<string> SplitSqlServerBatches(string sql)
    {
        foreach (var raw in Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (raw.Contains("CREATE DATABASE", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var batch = Regex.Replace(raw, @"^\s*USE\s+\[?\w+\]?\s*;?\s*$", string.Empty, RegexOptions.Multiline | RegexOptions.IgnoreCase);
            var hasCode = batch.Split('\n').Any(l => l.Trim().Length > 0 && !l.TrimStart().StartsWith("--", StringComparison.Ordinal));
            if (hasCode)
            {
                yield return batch.Trim();
            }
        }
    }

    /// <summary>Barrera de seguridad: la carga nunca debe ejecutarse fuera de la base temporal.</summary>
    private static async Task EnsureSqlServerTempDatabaseAsync(DbConnection conn)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT DB_NAME();";
        var current = (string?)await cmd.ExecuteScalarAsync();
        if (!string.Equals(current, SsDatabase, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Seguridad: la conexión cambió a la base '{current}'. Se detiene la prueba de volumen.");
        }
    }

    private static async Task ExecAsync(DbConnection conn, string sql, int timeoutSeconds = 120)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = timeoutSeconds;
        await cmd.ExecuteNonQueryAsync();
    }

    private static string SqlServerBulkSql(int volume) => $@"
SET NOCOUNT ON;
DECLARE @maxSeed BIGINT = (SELECT MAX(id_libro) FROM dbo.libro);
DECLARE @ed BIGINT = (SELECT MIN(id_editorial) FROM dbo.editorial);
DECLARE @idi BIGINT = (SELECT MIN(id_idioma) FROM dbo.idioma);
DECLARE @fmt BIGINT = (SELECT MIN(id_formato_libro) FROM dbo.formato_libro);
DECLARE @tc BIGINT = (SELECT MIN(id_tipo_colaborador) FROM dbo.tipo_colaborador);
DECLARE @minA BIGINT = (SELECT MIN(id_autor) FROM dbo.autor);
DECLARE @cntA BIGINT = (SELECT COUNT(*) FROM dbo.autor);
DECLARE @minG BIGINT = (SELECT MIN(id_genero) FROM dbo.genero);
DECLARE @cntG BIGINT = (SELECT COUNT(*) FROM dbo.genero);

;WITH n AS (
    SELECT TOP ({volume}) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS INT) AS i
    FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c
)
INSERT INTO dbo.libro (titulo_original, anio_publicacion_original, descripcion, creado_por, estatus)
SELECT CONCAT(N'Título de prueba de volumen #', i), 1900 + (i % 125), N'{LoadNote}', 1, 'ACTIVO' FROM n;

INSERT INTO dbo.edicion (id_libro, id_editorial, id_idioma, id_formato_libro, isbn_13, anio_edicion, numero_paginas, descripcion, creado_por, estatus)
SELECT id_libro, @ed, @idi, @fmt, CONCAT('979', RIGHT(CONCAT('0000000000', CAST(id_libro AS VARCHAR(20))), 10)),
       2000 + CAST(id_libro % 25 AS INT), 100 + CAST(id_libro % 700 AS INT), N'{LoadNote}', 1, 'ACTIVO'
FROM dbo.libro WHERE id_libro > @maxSeed;

INSERT INTO dbo.libro_autor (id_libro, id_autor, id_tipo_colaborador, orden_credito, descripcion, creado_por, estatus)
SELECT id_libro, @minA + (id_libro % @cntA), @tc, 1, N'{LoadNote}', 1, 'ACTIVO' FROM dbo.libro WHERE id_libro > @maxSeed;

INSERT INTO dbo.libro_genero (id_libro, id_genero, descripcion, creado_por, estatus)
SELECT id_libro, @minG + (id_libro % @cntG), N'{LoadNote}', 1, 'ACTIVO' FROM dbo.libro WHERE id_libro > @maxSeed;";

    private static string PostgresBulkSql(int volume) => $@"
DO $$
DECLARE
    max_seed BIGINT; ed BIGINT; idi BIGINT; fmt BIGINT; tc BIGINT;
    min_a BIGINT; cnt_a BIGINT; min_g BIGINT; cnt_g BIGINT;
BEGIN
    SELECT MAX(id_libro) INTO max_seed FROM libro;
    SELECT MIN(id_editorial) INTO ed FROM editorial;
    SELECT MIN(id_idioma) INTO idi FROM idioma;
    SELECT MIN(id_formato_libro) INTO fmt FROM formato_libro;
    SELECT MIN(id_tipo_colaborador) INTO tc FROM tipo_colaborador;
    SELECT MIN(id_autor), COUNT(*) INTO min_a, cnt_a FROM autor;
    SELECT MIN(id_genero), COUNT(*) INTO min_g, cnt_g FROM genero;

    INSERT INTO libro (titulo_original, anio_publicacion_original, descripcion, creado_por, estatus)
    SELECT 'Título de prueba de volumen #' || i, 1900 + (i % 125), '{LoadNote}', 1, 'ACTIVO'
    FROM generate_series(1, {volume}) AS g(i);

    INSERT INTO edicion (id_libro, id_editorial, id_idioma, id_formato_libro, isbn_13, anio_edicion, numero_paginas, descripcion, creado_por, estatus)
    SELECT id_libro, ed, idi, fmt, '979' || lpad(id_libro::text, 10, '0'),
           2000 + (id_libro % 25)::int, 100 + (id_libro % 700)::int, '{LoadNote}', 1, 'ACTIVO'
    FROM libro WHERE id_libro > max_seed;

    INSERT INTO libro_autor (id_libro, id_autor, id_tipo_colaborador, orden_credito, descripcion, creado_por, estatus)
    SELECT id_libro, min_a + (id_libro % cnt_a), tc, 1, '{LoadNote}', 1, 'ACTIVO' FROM libro WHERE id_libro > max_seed;

    INSERT INTO libro_genero (id_libro, id_genero, descripcion, creado_por, estatus)
    SELECT id_libro, min_g + (id_libro % cnt_g), '{LoadNote}', 1, 'ACTIVO' FROM libro WHERE id_libro > max_seed;
END $$;";
}
