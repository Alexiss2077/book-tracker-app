using System.Globalization;
using System.Runtime.CompilerServices;
using BookTracker.Web.Models;
using BookTracker.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BookTracker.Web.Data.Interceptors;

/// <summary>
/// Interceptor transversal que garantiza:
/// 1) Llenado automático en servidor de campos de auditoría (EntidadBase).
/// 2) Conversión de toda eliminación (Remove) en baja lógica (INACTIVO).
/// 3) Registro en auditoria_transaccion y auditoria_detalle_cambio con enmascaramiento de secretos.
/// </summary>
public sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    public const string ActiveStatus = "ACTIVO";
    public const string InactiveStatus = "INACTIVO";
    public const string RedactedPlaceholder = "[PROTEGIDO]";
    private const long SystemActorId = 1L;

    private static readonly string[] SecretColumnTokens =
    [
        "hash",
        "contrasena",
        "password",
        "secreto",
        "secret",
        "token",
        "codigo_respaldo",
        "huella"
    ];

    private static readonly HashSet<string> AuditSkippedProperties = new(StringComparer.Ordinal)
    {
        "CreadoPor",
        "FechaCreacion",
        "ModificadoPor",
        "FechaModificacion",
        "EliminadoPor",
        "FechaEliminacion"
    };

    private static readonly IReadOnlyDictionary<(Type EntityType, string PropertyName), string> NeutralStringFallbacks =
        new Dictionary<(Type, string), string>
        {
            [(typeof(CredencialUsuario), "AlgoritmoHash")] = "argon2id",
            [(typeof(HistorialCredencial), "AlgoritmoHash")] = "argon2id",
            [(typeof(PreferenciaUsuario), "VisibilidadPerfil")] = "PUBLICO",
            [(typeof(SolicitudArco), "EstadoSolicitud")] = "RECIBIDA",
            [(typeof(Etiqueta), "ColorHex")] = "#3B82F6",
            [(typeof(Adquisicion), "Moneda")] = "MXN",
            [(typeof(Resena), "Visibilidad")] = "PUBLICO",
            [(typeof(ClubLectura), "Privacidad")] = "PUBLICO"
        };

    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly ConditionalWeakTable<DbContext, List<PendingAuditRecord>> _pendingAddedAudits = new();
    private readonly ConditionalWeakTable<DbContext, AuditGuardState> _reentrancyGuards = new();

    public AuditSaveChangesInterceptor(ICurrentUser currentUser, IClock clock)
    {
        _currentUser = currentUser;
        _clock = clock;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
        {
            ProcessBeforeSave(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            ProcessBeforeSave(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (eventData.Context is not null)
        {
            FlushAddedAudits(eventData.Context);
        }

        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            await FlushAddedAuditsAsync(eventData.Context, cancellationToken);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (eventData.Context is not null)
        {
            _pendingAddedAudits.Remove(eventData.Context);
        }

        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            _pendingAddedAudits.Remove(eventData.Context);
        }

        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void ProcessBeforeSave(DbContext context)
    {
        var guard = _reentrancyGuards.GetOrCreateValue(context);
        if (guard.IsWritingAudit)
        {
            return;
        }

        var utcNow = EnsureUtc(_clock.UtcNow);
        var actorId = _currentUser.UserId;
        var effectiveActorId = actorId ?? SystemActorId;
        var ipAddress = _currentUser.IpAddress;

        var pendingAdded = new List<PendingAuditRecord>();
        var immediateAudits = new List<AuditoriaTransaccion>();

        // Snapshot para evitar modificar la colección durante la iteración
        var entries = context.ChangeTracker.Entries().ToList();

        foreach (var entry in entries)
        {
            if (entry.State is EntityState.Detached or EntityState.Unchanged)
            {
                continue;
            }

            if (IsAuditEntity(entry.Entity))
            {
                NormalizeAuditEntityFields(entry, utcNow, effectiveActorId);
                continue;
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    HandleAdded(entry, utcNow, actorId, effectiveActorId);
                    pendingAdded.Add(CaptureAddedAudit(entry, utcNow, actorId, effectiveActorId, ipAddress));
                    break;

                case EntityState.Modified:
                    var reactivation = IsReactivation(entry);
                    HandleModified(entry, utcNow, effectiveActorId, reactivation);
                    // La BD solo admite INSERT/UPDATE/BAJA_LOGICA: la reactivación se registra como UPDATE (estatus INACTIVO → ACTIVO)
                    var modAudit = BuildImmediateAudit(entry, "UPDATE", utcNow, actorId, effectiveActorId, ipAddress,
                        reactivation ? "Reactivación (UPDATE)" : null);
                    if (modAudit is not null)
                    {
                        immediateAudits.Add(modAudit);
                    }
                    break;

                case EntityState.Deleted:
                    HandleSoftDelete(entry, utcNow, effectiveActorId);
                    var delAudit = BuildImmediateAudit(entry, "BAJA_LOGICA", utcNow, actorId, effectiveActorId, ipAddress);
                    if (delAudit is not null)
                    {
                        immediateAudits.Add(delAudit);
                    }
                    break;
            }
        }

        if (pendingAdded.Count > 0)
        {
            _pendingAddedAudits.Remove(context);
            _pendingAddedAudits.Add(context, pendingAdded);
        }
        else
        {
            _pendingAddedAudits.Remove(context);
        }

        if (immediateAudits.Count > 0)
        {
            guard.IsWritingAudit = true;
            try
            {
                foreach (var audit in immediateAudits)
                {
                    context.Add(audit);
                }
            }
            finally
            {
                guard.IsWritingAudit = false;
            }
        }
    }

    private void FlushAddedAudits(DbContext context)
    {
        if (!_pendingAddedAudits.TryGetValue(context, out var pending) || pending.Count == 0)
        {
            return;
        }

        _pendingAddedAudits.Remove(context);
        var guard = _reentrancyGuards.GetOrCreateValue(context);
        if (guard.IsWritingAudit)
        {
            return;
        }

        guard.IsWritingAudit = true;
        try
        {
            AddPendingAuditEntities(context, pending);
            context.SaveChanges();
        }
        finally
        {
            guard.IsWritingAudit = false;
        }
    }

    private async Task FlushAddedAuditsAsync(DbContext context, CancellationToken cancellationToken)
    {
        if (!_pendingAddedAudits.TryGetValue(context, out var pending) || pending.Count == 0)
        {
            return;
        }

        _pendingAddedAudits.Remove(context);
        var guard = _reentrancyGuards.GetOrCreateValue(context);
        if (guard.IsWritingAudit)
        {
            return;
        }

        guard.IsWritingAudit = true;
        try
        {
            AddPendingAuditEntities(context, pending);
            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            guard.IsWritingAudit = false;
        }
    }

    private static void AddPendingAuditEntities(DbContext context, List<PendingAuditRecord> pending)
    {
        foreach (var item in pending)
        {
            var pkValue = ExtractPrimaryKey(item.Entry);
            var tx = new AuditoriaTransaccion
            {
                IdUsuario = item.ActorId,
                NombreTabla = item.TableName,
                IdRegistroAfectado = pkValue,
                TipoOperacion = "INSERT",
                IpOrigen = item.IpAddress,
                FechaOperacion = item.UtcNow,
                Descripcion = $"INSERT en {item.TableName} (id={pkValue})",
                CreadoPor = item.EffectiveActorId,
                FechaCreacion = item.UtcNow,
                Estatus = ActiveStatus
            };

            foreach (var detail in item.Details)
            {
                tx.AuditoriaDetalleCambio.Add(new AuditoriaDetalleCambio
                {
                    NombreColumna = detail.ColumnName,
                    ValorAnterior = null,
                    ValorNuevo = detail.NewValue,
                    CreadoPor = item.EffectiveActorId,
                    FechaCreacion = item.UtcNow,
                    Estatus = ActiveStatus
                });
            }

            context.Add(tx);
        }
    }

    private static void HandleAdded(EntityEntry entry, DateTime utcNow, long? actorId, long effectiveActorId)
    {
        ApplyActorProperty(entry, "CreadoPor", actorId, effectiveActorId);
        SetPropertyValue(entry, "FechaCreacion", utcNow);
        SetPropertyValue(entry, "Estatus", ActiveStatus);

        SetPropertyIfExists(entry, "ModificadoPor", null);
        SetPropertyIfExists(entry, "FechaModificacion", null);
        SetPropertyIfExists(entry, "EliminadoPor", null);
        SetPropertyIfExists(entry, "FechaEliminacion", null);

        ApplyNonAuditDefaultsAndUtc(entry, utcNow);
    }

    /// <summary>Reactivación de una baja lógica: estatus pasa de INACTIVO a ACTIVO.</summary>
    private static bool IsReactivation(EntityEntry entry)
    {
        var estatus = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Estatus");
        return estatus is { IsModified: true } &&
               string.Equals(estatus.OriginalValue as string, InactiveStatus, StringComparison.Ordinal) &&
               string.Equals(estatus.CurrentValue as string, ActiveStatus, StringComparison.Ordinal);
    }

    private static void HandleModified(EntityEntry entry, DateTime utcNow, long effectiveActorId, bool reactivation = false)
    {
        MarkPropertyUnmodified(entry, "CreadoPor");
        MarkPropertyUnmodified(entry, "FechaCreacion");
        if (reactivation)
        {
            // Al reactivar se limpian los datos de la baja; quién la hizo y cuándo quedan en la auditoría
            SetPropertyIfExists(entry, "EliminadoPor", null);
            SetPropertyIfExists(entry, "FechaEliminacion", null);
        }
        else
        {
            MarkPropertyUnmodified(entry, "EliminadoPor");
            MarkPropertyUnmodified(entry, "FechaEliminacion");
        }

        var estatusProp = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Estatus");
        if (estatusProp is not null && string.IsNullOrWhiteSpace(estatusProp.CurrentValue as string))
        {
            estatusProp.IsModified = false;
        }

        SetPropertyValue(entry, "ModificadoPor", effectiveActorId);
        SetPropertyValue(entry, "FechaModificacion", utcNow);

        NormalizeModifiedUtcDates(entry);
    }

    private static void HandleSoftDelete(EntityEntry entry, DateTime utcNow, long effectiveActorId)
    {
        var modifiedBeforeDelete = entry.Properties
            .Where(p => !p.Metadata.IsPrimaryKey()
                && p.Metadata.Name is not ("Estatus" or "EliminadoPor" or "FechaEliminacion")
                && (p.IsModified || !Equals(p.CurrentValue, p.OriginalValue)))
            .ToList();

        // Convertir Delete en Update lógico preservando cambios explícitos previos (ej. FechaCierre)
        entry.State = EntityState.Unchanged;

        foreach (var prop in modifiedBeforeDelete)
        {
            prop.IsModified = true;
        }

        SetPropertyValue(entry, "Estatus", InactiveStatus);
        SetPropertyValue(entry, "EliminadoPor", effectiveActorId);
        SetPropertyValue(entry, "FechaEliminacion", utcNow);
    }

    private static void NormalizeAuditEntityFields(EntityEntry entry, DateTime utcNow, long effectiveActorId)
    {
        if (entry.State == EntityState.Added)
        {
            var creadoProp = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "CreadoPor");
            if (creadoProp is not null && Convert.ToInt64(creadoProp.CurrentValue ?? 0L, CultureInfo.InvariantCulture) <= 0)
            {
                creadoProp.CurrentValue = effectiveActorId;
            }

            var fechaProp = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "FechaCreacion");
            if (fechaProp is not null && fechaProp.CurrentValue is DateTime dt && dt == default)
            {
                fechaProp.CurrentValue = utcNow;
            }

            var estProp = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Estatus");
            if (estProp is not null && string.IsNullOrWhiteSpace(estProp.CurrentValue as string))
            {
                estProp.CurrentValue = ActiveStatus;
            }
        }

        NormalizeModifiedUtcDates(entry);
    }

    private static void ApplyNonAuditDefaultsAndUtc(EntityEntry entry, DateTime utcNow)
    {
        var entityType = entry.Entity.GetType();
        foreach (var prop in entry.Properties)
        {
            if (prop.Metadata.IsPrimaryKey())
            {
                continue;
            }

            if (prop.Metadata.ClrType == typeof(DateTime))
            {
                if (prop.CurrentValue is DateTime dt)
                {
                    WriteUtc(prop, dt == default ? utcNow : EnsureUtc(dt));
                }
            }
            else if (prop.Metadata.ClrType == typeof(DateTime?) && prop.CurrentValue is DateTime ndt)
            {
                WriteUtc(prop, EnsureUtc(ndt));
            }
            else if (prop.Metadata.ClrType == typeof(string) && prop.CurrentValue is null &&
                     NeutralStringFallbacks.TryGetValue((entityType, prop.Metadata.Name), out var fallback))
            {
                prop.CurrentValue = fallback;
            }
        }
    }

    private static void NormalizeModifiedUtcDates(EntityEntry entry)
    {
        foreach (var prop in entry.Properties)
        {
            if (prop.CurrentValue is DateTime dt)
            {
                WriteUtc(prop, EnsureUtc(dt));
            }
        }
    }

    private static PendingAuditRecord CaptureAddedAudit(
        EntityEntry entry,
        DateTime utcNow,
        long? actorId,
        long effectiveActorId,
        string? ipAddress)
    {
        var tableName = entry.Metadata.GetTableName() ?? entry.Metadata.ClrType.Name;
        var details = new List<PendingAuditDetail>();

        foreach (var prop in entry.Properties)
        {
            if (prop.Metadata.IsPrimaryKey() || AuditSkippedProperties.Contains(prop.Metadata.Name))
            {
                continue;
            }

            var colName = prop.Metadata.GetColumnName() ?? prop.Metadata.Name;
            var newVal = FormatAuditValue(colName, prop.CurrentValue);
            if (newVal is not null)
            {
                details.Add(new PendingAuditDetail(colName, newVal));
            }
        }

        return new PendingAuditRecord(entry, tableName, utcNow, actorId, effectiveActorId, ipAddress, details);
    }

    private static AuditoriaTransaccion? BuildImmediateAudit(
        EntityEntry entry,
        string operation,
        DateTime utcNow,
        long? actorId,
        long effectiveActorId,
        string? ipAddress,
        string? label = null)
    {
        var tableName = entry.Metadata.GetTableName() ?? entry.Metadata.ClrType.Name;
        var pkValue = ExtractPrimaryKey(entry);
        var details = new List<AuditoriaDetalleCambio>();

        foreach (var prop in entry.Properties)
        {
            if (prop.Metadata.IsPrimaryKey() || !prop.IsModified || AuditSkippedProperties.Contains(prop.Metadata.Name))
            {
                continue;
            }

            if (Equals(prop.OriginalValue, prop.CurrentValue))
            {
                continue;
            }

            var colName = prop.Metadata.GetColumnName() ?? prop.Metadata.Name;
            var oldVal = FormatAuditValue(colName, prop.OriginalValue);
            var newVal = FormatAuditValue(colName, prop.CurrentValue);

            if (!IsSecretColumn(colName) && string.Equals(oldVal, newVal, StringComparison.Ordinal))
            {
                continue;
            }

            details.Add(new AuditoriaDetalleCambio
            {
                NombreColumna = colName,
                ValorAnterior = oldVal,
                ValorNuevo = newVal,
                CreadoPor = effectiveActorId,
                FechaCreacion = utcNow,
                Estatus = ActiveStatus
            });
        }

        if (details.Count == 0 && operation == "UPDATE")
        {
            return null;
        }

        var tx = new AuditoriaTransaccion
        {
            IdUsuario = actorId,
            NombreTabla = tableName,
            IdRegistroAfectado = pkValue,
            TipoOperacion = operation,
            IpOrigen = ipAddress,
            FechaOperacion = utcNow,
            Descripcion = $"{label ?? operation} en {tableName} (id={pkValue})",
            CreadoPor = effectiveActorId,
            FechaCreacion = utcNow,
            Estatus = ActiveStatus
        };

        foreach (var d in details)
        {
            tx.AuditoriaDetalleCambio.Add(d);
        }

        return tx;
    }

    private static string? FormatAuditValue(string columnName, object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (IsSecretColumn(columnName))
        {
            return RedactedPlaceholder;
        }

        return value switch
        {
            DateTime dt => EnsureUtc(dt).ToString("O", CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };
    }

    public static bool IsSecretColumn(string columnName)
    {
        foreach (var token in SecretColumnTokens)
        {
            if (columnName.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAuditEntity(object entity) =>
        entity is AuditoriaTransaccion or AuditoriaDetalleCambio;

    private static void ApplyActorProperty(EntityEntry entry, string propertyName, long? actorId, long effectiveActorId)
    {
        var prop = entry.Properties.FirstOrDefault(p => p.Metadata.Name == propertyName);
        if (prop is null)
        {
            return;
        }

        prop.CurrentValue = prop.Metadata.IsNullable ? actorId : effectiveActorId;
    }

    private static void SetPropertyValue(EntityEntry entry, string propertyName, object? value)
    {
        var prop = entry.Properties.FirstOrDefault(p => p.Metadata.Name == propertyName);
        if (prop is not null)
        {
            prop.CurrentValue = value;
            prop.IsModified = true;
        }
    }

    private static void SetPropertyIfExists(EntityEntry entry, string propertyName, object? value)
    {
        var prop = entry.Properties.FirstOrDefault(p => p.Metadata.Name == propertyName);
        if (prop is not null)
        {
            prop.CurrentValue = value;
        }
    }

    private static void MarkPropertyUnmodified(EntityEntry entry, string propertyName)
    {
        var prop = entry.Properties.FirstOrDefault(p => p.Metadata.Name == propertyName);
        if (prop is not null)
        {
            prop.IsModified = false;
        }
    }

    private static long ExtractPrimaryKey(EntityEntry entry)
    {
        var pkProp = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
        if (pkProp?.CurrentValue is null)
        {
            return 0L;
        }

        return Convert.ToInt64(pkProp.CurrentValue, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Asigna una fecha UTC. EF Core compara DateTime sin tomar en cuenta Kind: si la fecha capturada en un formulario
    /// (Kind=Unspecified) solo cambia de Kind, EF no reemplaza el valor y Npgsql rechaza escribirla en una columna
    /// timestamptz. Por eso, cuando el Kind no cambió, se escribe directamente en la propiedad de la entidad.
    /// </summary>
    private static void WriteUtc(PropertyEntry prop, DateTime utcValue)
    {
        prop.CurrentValue = utcValue;
        if (prop.CurrentValue is DateTime current && current.Kind != DateTimeKind.Utc &&
            prop.Metadata.PropertyInfo is { CanWrite: true } clrProperty)
        {
            clrProperty.SetValue(prop.EntityEntry.Entity, utcValue);
        }
    }

    private static DateTime EnsureUtc(DateTime dt) =>
        dt.Kind == DateTimeKind.Utc
            ? dt
            : DateTime.SpecifyKind(dt.Kind == DateTimeKind.Local ? dt.ToUniversalTime() : dt, DateTimeKind.Utc);

    private sealed class AuditGuardState
    {
        public bool IsWritingAudit { get; set; }
    }

    private sealed record PendingAuditDetail(string ColumnName, string NewValue);

    private sealed record PendingAuditRecord(
        EntityEntry Entry,
        string TableName,
        DateTime UtcNow,
        long? ActorId,
        long EffectiveActorId,
        string? IpAddress,
        List<PendingAuditDetail> Details);
}
