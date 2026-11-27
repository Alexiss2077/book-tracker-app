using System.Text.Json;
using System.Text.Json.Nodes;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Data.Interceptors;
using BookTracker.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookTracker.Web.Services;

public sealed record EngineProbeResult(
    string EngineKey,
    string DisplayName,
    bool IsConfigured,
    bool IsReachable,
    long LatencyMs,
    int TableCount,
    int ForeignKeyCount,
    int BusinessIndexCount,
    int ActiveUserCount,
    string? ErrorMessage);

public sealed record ParityVerificationResult(
    bool IsParityValid,
    EngineProbeResult Postgres,
    EngineProbeResult SqlServer,
    IReadOnlyList<string> Issues);

public sealed record HotSwapStatusDto(
    string ActiveProvider,
    string ActiveDisplayName,
    string SessionEpoch,
    FailoverPolicyOptions FailoverPolicy,
    ParityVerificationResult Parity);

public sealed record HotSwapSwitchResult(
    bool Success,
    string PreviousProvider,
    string CurrentProvider,
    string Message,
    ParityVerificationResult? Parity);

public interface IHotSwapService
{
    string CurrentEpoch { get; }
    Task<EngineProbeResult> ProbeEngineAsync(string engineKey, CancellationToken cancellationToken = default);
    Task<ParityVerificationResult> VerifyParityAsync(CancellationToken cancellationToken = default);
    Task<HotSwapStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);
    Task<HotSwapSwitchResult> SwitchEngineAsync(string targetEngine, CancellationToken cancellationToken = default);
}

/// <summary>
/// Servicio de conmutación en caliente (Hot-Swap) entre PostgreSQL 18 y SQL Server 2022.
/// Opera sobre dos bases independientes sin replicación y sin auto-fallback.
/// </summary>
public sealed class HotSwapService : IHotSwapService
{
    public const int ExpectedTableCount = 100;
    public const int ExpectedForeignKeyCount = 432;
    public const int ExpectedBusinessIndexCount = 140;

    private static readonly SemaphoreSlim SwitchLock = new(1, 1);
    private readonly IOptionsMonitor<HotSwapOptions> _optionsMonitor;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly HotSwapEpochProvider _epochProvider;
    private readonly ILogger<HotSwapService> _logger;

    public HotSwapService(
        IOptionsMonitor<HotSwapOptions> optionsMonitor,
        IConfiguration configuration,
        IHostEnvironment environment,
        ICurrentUser currentUser,
        IClock clock,
        HotSwapEpochProvider epochProvider,
        ILogger<HotSwapService> logger)
    {
        _optionsMonitor = optionsMonitor;
        _configuration = configuration;
        _environment = environment;
        _currentUser = currentUser;
        _clock = clock;
        _epochProvider = epochProvider;
        _logger = logger;
    }

    public string CurrentEpoch => _epochProvider.CurrentEpoch;

    public async Task<HotSwapStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var opts = _optionsMonitor.CurrentValue;
        var active = opts.NormalizedActiveProvider;
        var displayName = opts.Engines.TryGetValue(active, out var meta) && !string.IsNullOrWhiteSpace(meta.DisplayName)
            ? meta.DisplayName
            : active;

        var parity = await VerifyParityAsync(cancellationToken);

        return new HotSwapStatusDto(
            active,
            displayName,
            CurrentEpoch,
            opts.FailoverPolicy,
            parity);
    }

    public async Task<ParityVerificationResult> VerifyParityAsync(CancellationToken cancellationToken = default)
    {
        var pg = await ProbeEngineAsync(HotSwapOptions.PostgresEngine, cancellationToken);
        var ss = await ProbeEngineAsync(HotSwapOptions.SqlServerEngine, cancellationToken);

        var issues = new List<string>();
        ValidateEngineProbe(pg, issues);
        ValidateEngineProbe(ss, issues);

        if (pg.IsReachable && ss.IsReachable)
        {
            if (pg.TableCount != ss.TableCount)
            {
                issues.Add($"Discrepancia de tablas: PostgreSQL={pg.TableCount}, SQL Server={ss.TableCount}.");
            }

            if (pg.ForeignKeyCount != ss.ForeignKeyCount)
            {
                issues.Add($"Discrepancia de llaves foráneas: PostgreSQL={pg.ForeignKeyCount}, SQL Server={ss.ForeignKeyCount}.");
            }

            if (pg.BusinessIndexCount != ss.BusinessIndexCount)
            {
                issues.Add($"Discrepancia de índices de negocio: PostgreSQL={pg.BusinessIndexCount}, SQL Server={ss.BusinessIndexCount}.");
            }
        }

        return new ParityVerificationResult(issues.Count == 0, pg, ss, issues);
    }

    public async Task<EngineProbeResult> ProbeEngineAsync(string engineKey, CancellationToken cancellationToken = default)
    {
        var normalized = HotSwapOptions.NormalizeEngineName(engineKey);
        var opts = _optionsMonitor.CurrentValue;
        var displayName = opts.Engines.TryGetValue(normalized, out var meta) && !string.IsNullOrWhiteSpace(meta.DisplayName)
            ? meta.DisplayName
            : normalized;

        var connKey = normalized == HotSwapOptions.PostgresEngine ? "Postgres" : "SqlServer";
        var connStr = _configuration.GetConnectionString(connKey);
        if (string.IsNullOrWhiteSpace(connStr))
        {
            return new EngineProbeResult(normalized, displayName, false, false, 0, 0, 0, 0, 0,
                $"Falta ConnectionStrings:{connKey} en configuración.");
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await using var context = CreateContextForEngine(normalized, connStr);
            var canConnect = await context.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
            {
                sw.Stop();
                return new EngineProbeResult(normalized, displayName, true, false, sw.ElapsedMilliseconds, 0, 0, 0, 0,
                    "No se pudo establecer conexión (ping fallido).");
            }

            // Consultas exclusivas de metadatos del sistema permitidas para verificación de paridad
            var (tablesSql, fksSql, idxSql) = normalized == HotSwapOptions.PostgresEngine
                ? (
                    "SELECT COUNT(*)::int AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'",
                    "SELECT COUNT(*)::int AS \"Value\" FROM information_schema.table_constraints WHERE constraint_schema = 'public' AND constraint_type = 'FOREIGN KEY'",
                    "SELECT COUNT(*)::int AS \"Value\" FROM pg_indexes WHERE schemaname = 'public' AND indexname LIKE 'idx_%'"
                )
                : (
                    "SELECT COUNT(*) AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_TYPE = 'BASE TABLE'",
                    "SELECT COUNT(*) AS [Value] FROM sys.foreign_keys WHERE SCHEMA_NAME(schema_id) = 'dbo'",
                    "SELECT COUNT(*) AS [Value] FROM sys.indexes i INNER JOIN sys.tables t ON i.object_id = t.object_id WHERE SCHEMA_NAME(t.schema_id) = 'dbo' AND i.is_primary_key = 0 AND i.is_unique_constraint = 0 AND i.name LIKE 'idx_%'"
                );

            var tables = await context.Database.SqlQueryRaw<int>(tablesSql).SingleAsync(cancellationToken);
            var fks = await context.Database.SqlQueryRaw<int>(fksSql).SingleAsync(cancellationToken);
            var indexes = await context.Database.SqlQueryRaw<int>(idxSql).SingleAsync(cancellationToken);
            var activeUsers = await context.Usuario.CountAsync(cancellationToken);

            sw.Stop();
            return new EngineProbeResult(normalized, displayName, true, true, sw.ElapsedMilliseconds, tables, fks, indexes, activeUsers, null);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogWarning(ex, "Error al sondear el motor {Engine}", normalized);
            return new EngineProbeResult(normalized, displayName, true, false, sw.ElapsedMilliseconds, 0, 0, 0, 0, ex.Message);
        }
    }

    public async Task<HotSwapSwitchResult> SwitchEngineAsync(string targetEngine, CancellationToken cancellationToken = default)
    {
        var target = HotSwapOptions.NormalizeEngineName(targetEngine);
        if (target is not (HotSwapOptions.PostgresEngine or HotSwapOptions.SqlServerEngine))
        {
            return new HotSwapSwitchResult(false, _optionsMonitor.CurrentValue.NormalizedActiveProvider,
                _optionsMonitor.CurrentValue.NormalizedActiveProvider,
                $"Motor destino inválido: '{targetEngine}'.", null);
        }

        await SwitchLock.WaitAsync(cancellationToken);
        try
        {
            var opts = _optionsMonitor.CurrentValue;
            var previous = opts.NormalizedActiveProvider;

            if (string.Equals(previous, target, StringComparison.Ordinal))
            {
                var currentParity = await VerifyParityAsync(cancellationToken);
                return new HotSwapSwitchResult(true, previous, target,
                    $"El motor activo ya es '{target}'.", currentParity);
            }

            // Política estricta: sin auto-fallback y con verificación previa obligatoria
            var parity = await VerifyParityAsync(cancellationToken);
            var targetProbe = target == HotSwapOptions.PostgresEngine ? parity.Postgres : parity.SqlServer;

            if (!targetProbe.IsReachable)
            {
                return new HotSwapSwitchResult(false, previous, previous,
                    $"Cambio abortado: el motor destino '{target}' no está disponible ({targetProbe.ErrorMessage}). Sin auto-fallback.",
                    parity);
            }

            if (opts.FailoverPolicy.RequireParityCheck && !parity.IsParityValid)
            {
                return new HotSwapSwitchResult(false, previous, previous,
                    $"Cambio abortado por política de paridad: {string.Join(" | ", parity.Issues)}",
                    parity);
            }

            // 1. Registrar auditoría e invalidar sesiones activas en el motor saliente (si está accesible)
            await RecordSwitchAuditAndInvalidateSessionsAsync(previous, target, cancellationToken);

            // 2. Actualizar hotswap_config.json de forma atómica
            await PersistActiveEngineAsync(target, cancellationToken);

            // 3. Registrar auditoría en el motor entrante para trazabilidad en ambas bases independientes
            await RecordSwitchAuditInTargetAsync(previous, target, cancellationToken);

            // 4. Rotar epoch de sesión para invalidar cookies emitidas bajo el motor anterior
            _epochProvider.Rotate();

            // 5. Recargar IConfigurationRoot para que IOptionsMonitor refleje el cambio de inmediato
            if (_configuration is IConfigurationRoot root)
            {
                root.Reload();
            }

            _logger.LogInformation("Hot-Swap completado: {Previous} -> {Target}", previous, target);

            return new HotSwapSwitchResult(
                true,
                previous,
                target,
                $"Motor conmutado correctamente de '{previous}' a '{target}'. Las sesiones activas anteriores han sido invalidadas.",
                parity);
        }
        finally
        {
            SwitchLock.Release();
        }
    }

    private async Task RecordSwitchAuditAndInvalidateSessionsAsync(string previous, string target, CancellationToken cancellationToken)
    {
        var connKey = previous == HotSwapOptions.PostgresEngine ? "Postgres" : "SqlServer";
        var connStr = _configuration.GetConnectionString(connKey);
        if (string.IsNullOrWhiteSpace(connStr))
        {
            return;
        }

        try
        {
            await using var context = CreateContextForEngine(previous, connStr);
            if (!await context.Database.CanConnectAsync(cancellationToken))
            {
                return;
            }

            var utcNow = _clock.UtcNow;
            var actorId = _currentUser.UserId ?? 1L;

            var activeSessions = await context.SesionUsuario
                .Where(s => s.FechaCierre == null && s.FechaExpiracion > utcNow)
                .ToListAsync(cancellationToken);
            foreach (var session in activeSessions)
            {
                session.FechaCierre = utcNow;
                context.Remove(session);
            }

            var tx = new AuditoriaTransaccion
            {
                IdUsuario = _currentUser.UserId,
                NombreTabla = "hotswap_config",
                IdRegistroAfectado = 0,
                TipoOperacion = "UPDATE",
                IpOrigen = _currentUser.IpAddress,
                FechaOperacion = utcNow,
                Descripcion = $"HOTSWAP_SWITCH: {previous} -> {target} (sesiones invalidadas: {activeSessions.Count})",
                CreadoPor = actorId,
                FechaCreacion = utcNow,
                Estatus = AuditSaveChangesInterceptor.ActiveStatus
            };
            tx.AuditoriaDetalleCambio.Add(new AuditoriaDetalleCambio
            {
                NombreColumna = "active_engine",
                ValorAnterior = previous,
                ValorNuevo = target,
                CreadoPor = actorId,
                FechaCreacion = utcNow,
                Estatus = AuditSaveChangesInterceptor.ActiveStatus
            });

            context.Add(tx);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo registrar auditoría saliente durante Hot-Swap {Previous} -> {Target}", previous, target);
        }
    }

    private async Task RecordSwitchAuditInTargetAsync(string previous, string target, CancellationToken cancellationToken)
    {
        var connKey = target == HotSwapOptions.PostgresEngine ? "Postgres" : "SqlServer";
        var connStr = _configuration.GetConnectionString(connKey);
        if (string.IsNullOrWhiteSpace(connStr))
        {
            return;
        }

        await using var context = CreateContextForEngine(target, connStr);
        var utcNow = _clock.UtcNow;
        var actorId = _currentUser.UserId ?? 1L;

        var tx = new AuditoriaTransaccion
        {
            IdUsuario = _currentUser.UserId,
            NombreTabla = "hotswap_config",
            IdRegistroAfectado = 0,
            TipoOperacion = "UPDATE",
            IpOrigen = _currentUser.IpAddress,
            FechaOperacion = utcNow,
            Descripcion = $"HOTSWAP_ACTIVATED: {target} desde {previous}",
            CreadoPor = actorId,
            FechaCreacion = utcNow,
            Estatus = AuditSaveChangesInterceptor.ActiveStatus
        };
        tx.AuditoriaDetalleCambio.Add(new AuditoriaDetalleCambio
        {
            NombreColumna = "active_engine",
            ValorAnterior = previous,
            ValorNuevo = target,
            CreadoPor = actorId,
            FechaCreacion = utcNow,
            Estatus = AuditSaveChangesInterceptor.ActiveStatus
        });

        context.Add(tx);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task PersistActiveEngineAsync(string target, CancellationToken cancellationToken)
    {
        var configPath = Path.Combine(_environment.ContentRootPath, "hotswap_config.json");
        var jsonText = await File.ReadAllTextAsync(configPath, cancellationToken);
        var rootNode = JsonNode.Parse(jsonText)?.AsObject()
            ?? throw new InvalidOperationException("No se pudo analizar hotswap_config.json.");

        rootNode["active_engine"] = target;

        var updatedJson = rootNode.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        var tempPath = configPath + ".tmp";
        await File.WriteAllTextAsync(tempPath, updatedJson, cancellationToken);
        File.Move(tempPath, configPath, overwrite: true);
    }

    private BookTrackerContext CreateContextForEngine(string normalizedEngine, string connectionString)
    {
        var interceptor = new AuditSaveChangesInterceptor(_currentUser, _clock);
        var builder = new DbContextOptionsBuilder<BookTrackerContext>();

        if (normalizedEngine == HotSwapOptions.PostgresEngine)
        {
            builder.UseNpgsql(connectionString);
        }
        else
        {
            builder.UseSqlServer(connectionString);
        }

        builder.AddInterceptors(interceptor);
        return new BookTrackerContext(builder.Options);
    }

    private static void ValidateEngineProbe(EngineProbeResult probe, List<string> issues)
    {
        if (!probe.IsConfigured)
        {
            issues.Add($"{probe.EngineKey}: cadena de conexión no configurada.");
            return;
        }

        if (!probe.IsReachable)
        {
            issues.Add($"{probe.EngineKey}: motor inaccesible ({probe.ErrorMessage}).");
            return;
        }

        if (probe.TableCount != ExpectedTableCount)
        {
            issues.Add($"{probe.EngineKey}: se esperaban {ExpectedTableCount} tablas y se encontraron {probe.TableCount}.");
        }

        if (probe.ForeignKeyCount != ExpectedForeignKeyCount)
        {
            issues.Add($"{probe.EngineKey}: se esperaban {ExpectedForeignKeyCount} llaves foráneas y se encontraron {probe.ForeignKeyCount}.");
        }

        if (probe.BusinessIndexCount != ExpectedBusinessIndexCount)
        {
            issues.Add($"{probe.EngineKey}: se esperaban {ExpectedBusinessIndexCount} índices de negocio y se encontraron {probe.BusinessIndexCount}.");
        }
    }
}
