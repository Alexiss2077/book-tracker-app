using System.Globalization;
using System.Text;
using System.Text.Json;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Privacy;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public sealed record ArcoSubmissionResult(bool Succeeded, string Message, string? Folio = null, DateTime? DeadlineUtc = null);
public sealed record ExportPackageResult(bool Succeeded, string Message, IReadOnlyList<ExportacionDatos> Exports);
public sealed record ExportDownloadFile(string FileName, string ContentType, byte[] Content, string Sha256Hex);

public interface IPrivacyArcoService
{
    DateTime CalculateBusinessDeadline(DateTime startUtc, int businessDays);
    Task<VersionAvisoPrivacidad?> GetActiveVersionRequiringConsentAsync(long userId, CancellationToken cancellationToken = default);
    Task<PrivacyNoticePageViewModel> GetPrivacyNoticePageAsync(long? userId, CancellationToken cancellationToken = default);
    Task<TermsEulaViewModel> GetTermsEulaPageAsync(long? userId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string Message)> AcceptActivePrivacyVersionAsync(
        long userId, string ipAddress, bool acceptPrivacy, bool acceptEula, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string Message)> PublishNewPrivacyVersionAsync(
        long actorId, PublishPrivacyVersionModel model, CancellationToken cancellationToken = default);
    Task<ArcoPortalViewModel> GetUserArcoPortalAsync(long userId, CancellationToken cancellationToken = default);
    Task<ArcoSubmissionResult> SubmitArcoRequestAsync(
        long userId, SubmitArcoInputModel input, CancellationToken cancellationToken = default);
    Task<ExportPackageResult> GeneratePortabilityExportsAsync(
        long targetUserId, string contextTag, CancellationToken cancellationToken = default);
    Task<ExportDownloadFile?> GetExportDownloadAsync(
        long requesterUserId, bool canResolveAll, long exportId, CancellationToken cancellationToken = default);
    Task<ArcoSubmissionResult> ExerciseDirectOppositionAsync(
        long userId, OppositionPreferencesInputModel input, CancellationToken cancellationToken = default);
    Task<ArcoOfficerDashboardViewModel> GetOfficerDashboardAsync(CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string Message)> ResolveArcoRequestAsync(
        long officerUserId, ResolveArcoInputModel input, CancellationToken cancellationToken = default);
}

public sealed class PrivacyArcoService : IPrivacyArcoService
{
    private const string RectificationMetadataMarker = "[RECTIFICACION_JSON]:";
    private const string OppositionDisabledTag = "OPOSICION_FINALIDADES_SECUNDARIAS=REVOCADA";

    private sealed record RectificationMetadata(
        string? Nombre,
        string? ApellidoPaterno,
        string? ApellidoMaterno,
        string? Pais,
        string? Biografia);

    private readonly BookTrackerContext _db;
    private readonly ICryptoService _crypto;
    private readonly IClock _clock;
    private readonly IWebHostEnvironment _env;

    public PrivacyArcoService(
        BookTrackerContext db,
        ICryptoService crypto,
        IClock clock,
        IWebHostEnvironment env)
    {
        _db = db;
        _crypto = crypto;
        _clock = clock;
        _env = env;
    }

    public DateTime CalculateBusinessDeadline(DateTime startUtc, int businessDays)
    {
        var current = startUtc;
        var added = 0;
        var target = Math.Max(1, businessDays);
        while (added < target)
        {
            current = current.AddDays(1);
            if (current.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            {
                added++;
            }
        }
        return current;
    }

    public async Task<VersionAvisoPrivacidad?> GetActiveVersionRequiringConsentAsync(long userId, CancellationToken cancellationToken = default)
    {
        var active = await GetActivePrivacyEntityAsync(cancellationToken);
        if (active is null)
        {
            return null;
        }

        var accepted = await _db.ConsentimientoPrivacidad.AnyAsync(
            c => c.IdUsuario == userId && c.IdVersionAvisoPrivacidad == active.IdVersionAvisoPrivacidad,
            cancellationToken);

        return accepted ? null : active;
    }

    public async Task<PrivacyNoticePageViewModel> GetPrivacyNoticePageAsync(long? userId, CancellationToken cancellationToken = default)
    {
        var allVersions = await _db.VersionAvisoPrivacidad
            .OrderByDescending(v => v.EsVigente)
            .ThenByDescending(v => v.IdVersionAvisoPrivacidad)
            .ToListAsync(cancellationToken);

        var active = allVersions.FirstOrDefault(v => v.EsVigente) ?? allVersions.First();
        var userConsents = new List<ConsentimientoPrivacidad>();
        var acceptedActive = false;

        if (userId is long uid)
        {
            userConsents = await _db.ConsentimientoPrivacidad
                .Include(c => c.IdVersionAvisoPrivacidadNavigation)
                .Where(c => c.IdUsuario == uid)
                .OrderByDescending(c => c.FechaAceptacion)
                .ToListAsync(cancellationToken);

            acceptedActive = userConsents.Any(c => c.IdVersionAvisoPrivacidad == active.IdVersionAvisoPrivacidad);
        }

        return new PrivacyNoticePageViewModel
        {
            ActiveVersion = active,
            AllVersions = allVersions,
            IsAuthenticated = userId.HasValue,
            HasAcceptedActiveVersion = acceptedActive,
            UserConsents = userConsents
        };
    }

    public async Task<TermsEulaViewModel> GetTermsEulaPageAsync(long? userId, CancellationToken cancellationToken = default)
    {
        var active = await GetActivePrivacyEntityAsync(cancellationToken)
            ?? throw new InvalidOperationException("No existe una versión de aviso de privacidad registrada.");

        var acceptedActive = userId is long uid && await _db.ConsentimientoPrivacidad.AnyAsync(
            c => c.IdUsuario == uid && c.IdVersionAvisoPrivacidad == active.IdVersionAvisoPrivacidad,
            cancellationToken);

        return new TermsEulaViewModel
        {
            ActiveVersion = active,
            IsAuthenticated = userId.HasValue,
            HasAcceptedActiveVersion = acceptedActive
        };
    }

    public async Task<(bool Succeeded, string Message)> AcceptActivePrivacyVersionAsync(
        long userId,
        string ipAddress,
        bool acceptPrivacy,
        bool acceptEula,
        CancellationToken cancellationToken = default)
    {
        if (!acceptPrivacy || !acceptEula)
        {
            return (false, "Debes aceptar expresamente el Aviso de Privacidad Integral y los Términos/EULA.");
        }

        var active = await GetActivePrivacyEntityAsync(cancellationToken);
        if (active is null)
        {
            return (false, "No hay una versión vigente del Aviso de Privacidad.");
        }

        var already = await _db.ConsentimientoPrivacidad.AnyAsync(
            c => c.IdUsuario == userId && c.IdVersionAvisoPrivacidad == active.IdVersionAvisoPrivacidad,
            cancellationToken);

        if (!already)
        {
            _db.ConsentimientoPrivacidad.Add(new ConsentimientoPrivacidad
            {
                IdUsuario = userId,
                IdVersionAvisoPrivacidad = active.IdVersionAvisoPrivacidad,
                FechaAceptacion = _clock.UtcNow,
                IpAceptacion = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress.Trim()[..Math.Min(ipAddress.Trim().Length, 50)],
                Descripcion = $"Re-aceptación expresa Aviso v{active.NumeroVersion} y EULA"
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return (true, $"Consentimiento registrado para la versión {active.NumeroVersion}.");
    }

    public async Task<(bool Succeeded, string Message)> PublishNewPrivacyVersionAsync(
        long actorId,
        PublishPrivacyVersionModel model,
        CancellationToken cancellationToken = default)
    {
        var normalizedVersion = model.NumeroVersion.Trim();
        var exists = await _db.VersionAvisoPrivacidad
            .IgnoreQueryFilters()
            .AnyAsync(v => v.NumeroVersion == normalizedVersion, cancellationToken);

        if (exists)
        {
            return (false, $"La versión '{normalizedVersion}' ya existe.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var currentActives = await _db.VersionAvisoPrivacidad
            .Where(v => v.EsVigente)
            .ToListAsync(cancellationToken);

        foreach (var prev in currentActives)
        {
            prev.EsVigente = false;
        }

        _db.VersionAvisoPrivacidad.Add(new VersionAvisoPrivacidad
        {
            NumeroVersion = normalizedVersion,
            ContenidoLegal = model.ContenidoLegal.Trim(),
            FechaVigencia = DateOnly.FromDateTime(_clock.UtcNow),
            EsVigente = true,
            Descripcion = string.IsNullOrWhiteSpace(model.Descripcion)
                ? $"Actualización de Aviso Integral v{normalizedVersion} publicada por Oficialía"
                : model.Descripcion.Trim()
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return (true, $"Versión {normalizedVersion} publicada como vigente. Los usuarios activos deberán re-aceptarla.");
    }

    public async Task<ArcoPortalViewModel> GetUserArcoPortalAsync(long userId, CancellationToken cancellationToken = default)
    {
        var types = await _db.TipoSolicitudArco
            .OrderBy(t => t.IdTipoSolicitudArco)
            .ToListAsync(cancellationToken);

        var requests = await _db.SolicitudArco
            .Include(s => s.IdTipoSolicitudArcoNavigation)
            .Include(s => s.IdUsuarioNavigation)
            .Where(s => s.IdUsuario == userId)
            .OrderByDescending(s => s.FechaSolicitud)
            .ThenByDescending(s => s.IdSolicitudArco)
            .ToListAsync(cancellationToken);

        var exports = await _db.ExportacionDatos
            .Where(e => e.IdUsuario == userId)
            .OrderByDescending(e => e.FechaSolicitud)
            .ThenByDescending(e => e.IdExportacionDatos)
            .ToListAsync(cancellationToken);

        var profile = await _db.PerfilUsuario.FirstOrDefaultAsync(p => p.IdUsuario == userId, cancellationToken);
        var prefs = await _db.PreferenciaUsuario.FirstOrDefaultAsync(p => p.IdUsuario == userId, cancellationToken);
        var notifEnabled = await _db.PreferenciaNotificacion.AnyAsync(n => n.IdUsuario == userId && n.Habilitado, cancellationToken);

        var secondaryAllowed = prefs is null ||
            string.IsNullOrWhiteSpace(prefs.Descripcion) ||
            !prefs.Descripcion.Contains(OppositionDisabledTag, StringComparison.Ordinal);

        return new ArcoPortalViewModel
        {
            AvailableTypes = types,
            MyRequests = requests.Select(MapSummary).ToList(),
            MyExports = exports,
            CurrentProfile = profile,
            CurrentPreferences = prefs,
            OptionalNotificationsEnabled = notifEnabled,
            SecondaryPurposesAllowed = secondaryAllowed,
            HasRecentPortabilityExport = exports.Count > 0,
            Opposition = new OppositionPreferencesInputModel
            {
                PermitirFinalidadesSecundarias = secondaryAllowed,
                PermitirNotificacionesOpcionales = notifEnabled
            }
        };
    }

    public async Task<ArcoSubmissionResult> SubmitArcoRequestAsync(
        long userId,
        SubmitArcoInputModel input,
        CancellationToken cancellationToken = default)
    {
        var code = input.CodigoArco.Trim().ToUpperInvariant();
        var tipo = await _db.TipoSolicitudArco.FirstOrDefaultAsync(t => t.CodigoArco == code, cancellationToken);
        if (tipo is null)
        {
            return new ArcoSubmissionResult(false, $"Tipo de solicitud ARCO no reconocido: '{code}'.");
        }

        var utcNow = _clock.UtcNow;
        var folio = await GenerateNextFolioAsync(utcNow.Year, cancellationToken);
        var detalle = input.DetalleSolicitud.Trim();

        if (code == "RECTIFICACION" && HasRectificationFields(input))
        {
            var meta = new RectificationMetadata(
                CleanOptional(input.RectificarNombre),
                CleanOptional(input.RectificarApellidoPaterno),
                CleanOptional(input.RectificarApellidoMaterno),
                CleanOptional(input.RectificarPais),
                CleanOptional(input.RectificarBiografia));
            detalle = $"{detalle}\n{RectificationMetadataMarker}{JsonSerializer.Serialize(meta)}";
        }

        var entity = new SolicitudArco
        {
            IdUsuario = userId,
            IdTipoSolicitudArco = tipo.IdTipoSolicitudArco,
            Folio = folio,
            EstadoSolicitud = "RECIBIDA",
            DetalleSolicitud = detalle,
            FechaSolicitud = utcNow,
            Descripcion = $"Solicitud {tipo.CodigoArco} radicada en línea ({tipo.PlazoDiasHabiles} días hábiles)"
        };

        _db.SolicitudArco.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        var deadline = CalculateBusinessDeadline(utcNow, tipo.PlazoDiasHabiles);
        return new ArcoSubmissionResult(
            true,
            $"Solicitud {folio} recibida. Plazo legal de respuesta: {tipo.PlazoDiasHabiles} días hábiles (límite {deadline:yyyy-MM-dd}).",
            folio,
            deadline);
    }

    public async Task<ExportPackageResult> GeneratePortabilityExportsAsync(
        long targetUserId,
        string contextTag,
        CancellationToken cancellationToken = default)
    {
        var utcNow = _clock.UtcNow;
        var payload = await BuildPersonalDataPayloadAsync(targetUserId, cancellationToken);
        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload, new JsonSerializerOptions { WriteIndented = true });
        var csvBytes = BuildPersonalDataCsvBytes(payload);

        var created = new List<ExportacionDatos>(2);
        var artifacts = new[]
        {
            (Format: "JSON", Ext: "json", Bytes: jsonBytes),
            (Format: "CSV", Ext: "csv", Bytes: csvBytes)
        };

        foreach (var item in artifacts)
        {
            var hash = _crypto.ComputeSha256Hex(Encoding.UTF8.GetString(item.Bytes));
            var exportRow = new ExportacionDatos
            {
                IdUsuario = targetUserId,
                FormatoArchivo = item.Format,
                EstadoExportacion = "DISPONIBLE",
                HashSha256 = hash,
                FechaSolicitud = utcNow,
                FechaExpiracion = utcNow.AddDays(10),
                Descripcion = $"Exportación ARCO/Portabilidad ({contextTag}) [{item.Format}]"
            };
            _db.ExportacionDatos.Add(exportRow);
            created.Add(exportRow);
        }

        await _db.SaveChangesAsync(cancellationToken);

        var exportDir = GetExportsDirectory();
        Directory.CreateDirectory(exportDir);

        await File.WriteAllBytesAsync(Path.Combine(exportDir, $"arco_u{targetUserId}_{created[0].IdExportacionDatos}.json"), jsonBytes, cancellationToken);
        await File.WriteAllBytesAsync(Path.Combine(exportDir, $"arco_u{targetUserId}_{created[1].IdExportacionDatos}.csv"), csvBytes, cancellationToken);

        return new ExportPackageResult(true, "Paquete de portabilidad JSON y CSV generado con firma SHA-256.", created);
    }

    public async Task<ExportDownloadFile?> GetExportDownloadAsync(
        long requesterUserId,
        bool canResolveAll,
        long exportId,
        CancellationToken cancellationToken = default)
    {
        var row = await _db.ExportacionDatos
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(e => e.IdExportacionDatos == exportId, cancellationToken);

        if (row is null || (!canResolveAll && row.IdUsuario != requesterUserId))
        {
            return null;
        }

        var isCsv = string.Equals(row.FormatoArchivo, "CSV", StringComparison.OrdinalIgnoreCase);
        var ext = isCsv ? "csv" : "json";
        var contentType = isCsv ? "text/csv; charset=utf-8" : "application/json; charset=utf-8";
        var filePath = Path.Combine(GetExportsDirectory(), $"arco_u{row.IdUsuario}_{row.IdExportacionDatos}.{ext}");

        byte[] content;
        if (File.Exists(filePath))
        {
            content = await File.ReadAllBytesAsync(filePath, cancellationToken);
        }
        else
        {
            var regenerated = await BuildPersonalDataPayloadAsync(row.IdUsuario, cancellationToken);
            content = isCsv
                ? BuildPersonalDataCsvBytes(regenerated)
                : JsonSerializer.SerializeToUtf8Bytes(regenerated, new JsonSerializerOptions { WriteIndented = true });
        }

        var actualHash = _crypto.ComputeSha256Hex(Encoding.UTF8.GetString(content));
        return new ExportDownloadFile(
            $"booktracker_datos_u{row.IdUsuario}_{row.IdExportacionDatos}.{ext}",
            contentType,
            content,
            actualHash);
    }

    public async Task<ArcoSubmissionResult> ExerciseDirectOppositionAsync(
        long userId,
        OppositionPreferencesInputModel input,
        CancellationToken cancellationToken = default)
    {
        var utcNow = _clock.UtcNow;
        var tipoOp = await _db.TipoSolicitudArco.FirstOrDefaultAsync(t => t.CodigoArco == "OPOSICION", cancellationToken);
        var folio = await GenerateNextFolioAsync(utcNow.Year, cancellationToken);

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        await ApplyOppositionToUserAsync(
            userId,
            allowSecondary: input.PermitirFinalidadesSecundarias,
            allowNotifications: input.PermitirNotificacionesOpcionales,
            folio,
            cancellationToken);

        if (tipoOp is not null)
        {
            _db.SolicitudArco.Add(new SolicitudArco
            {
                IdUsuario = userId,
                IdTipoSolicitudArco = tipoOp.IdTipoSolicitudArco,
                Folio = folio,
                EstadoSolicitud = "RESUELTA",
                DetalleSolicitud = string.IsNullOrWhiteSpace(input.Motivo)
                    ? $"Actualización de oposición/finalidades secundarias (Secundarias={input.PermitirFinalidadesSecundarias}, Notif={input.PermitirNotificacionesOpcionales})."
                    : input.Motivo.Trim(),
                Resolucion = "Preferencia aplicada automáticamente conforme al Art. 26 LFPDPPP.",
                FechaSolicitud = utcNow,
                FechaResolucion = utcNow,
                Descripcion = $"Oposición {folio} aplicada"
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new ArcoSubmissionResult(
            true,
            $"Preferencias de oposición actualizadas y registradas bajo el folio {folio}.",
            folio,
            CalculateBusinessDeadline(utcNow, tipoOp?.PlazoDiasHabiles ?? 20));
    }

    public async Task<ArcoOfficerDashboardViewModel> GetOfficerDashboardAsync(CancellationToken cancellationToken = default)
    {
        var active = await GetActivePrivacyEntityAsync(cancellationToken)
            ?? throw new InvalidOperationException("No existe versión de aviso de privacidad.");

        var allArco = await _db.SolicitudArco
            .IgnoreQueryFilters()
            .Include(s => s.IdTipoSolicitudArcoNavigation)
            .Include(s => s.IdUsuarioNavigation)
            .OrderByDescending(s => s.FechaSolicitud)
            .ThenByDescending(s => s.IdSolicitudArco)
            .Take(100)
            .ToListAsync(cancellationToken);

        var totalConsents = await _db.ConsentimientoPrivacidad.CountAsync(cancellationToken);
        var totalActiveUsers = await _db.Usuario.CountAsync(cancellationToken);
        var acceptedActiveUsers = await _db.ConsentimientoPrivacidad
            .Where(c => c.IdVersionAvisoPrivacidad == active.IdVersionAvisoPrivacidad)
            .Select(c => c.IdUsuario)
            .Distinct()
            .CountAsync(cancellationToken);

        return new ArcoOfficerDashboardViewModel
        {
            PendingRequests = allArco
                .Where(s => s.EstadoSolicitud is "RECIBIDA" or "EN_REVISION")
                .Select(MapSummary)
                .ToList(),
            ClosedRequests = allArco
                .Where(s => s.EstadoSolicitud is "RESUELTA" or "RECHAZADA")
                .Select(MapSummary)
                .ToList(),
            ActiveVersion = active,
            TotalConsentsCount = totalConsents,
            TotalActiveUsersCount = totalActiveUsers,
            ActiveUsersAcceptedCount = acceptedActiveUsers,
            NewVersion = new PublishPrivacyVersionModel
            {
                NumeroVersion = IncrementSuggestedVersion(active.NumeroVersion),
                ContenidoLegal = active.ContenidoLegal
            }
        };
    }

    public async Task<(bool Succeeded, string Message)> ResolveArcoRequestAsync(
        long officerUserId,
        ResolveArcoInputModel input,
        CancellationToken cancellationToken = default)
    {
        var targetStatus = input.Accion.Trim().ToUpperInvariant();
        if (targetStatus is not ("RESUELTA" or "RECHAZADA"))
        {
            return (false, "Estado de resolución inválido.");
        }

        var solicitud = await _db.SolicitudArco
            .Include(s => s.IdTipoSolicitudArcoNavigation)
            .FirstOrDefaultAsync(s => s.IdSolicitudArco == input.IdSolicitudArco, cancellationToken);

        if (solicitud is null)
        {
            return (false, "Solicitud ARCO no encontrada.");
        }

        if (solicitud.EstadoSolicitud is "RESUELTA" or "RECHAZADA")
        {
            return (false, $"La solicitud {solicitud.Folio} ya se encuentra cerrada ({solicitud.EstadoSolicitud}).");
        }

        var utcNow = _clock.UtcNow;
        var code = solicitud.IdTipoSolicitudArcoNavigation.CodigoArco;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (targetStatus == "RESUELTA")
        {
            switch (code)
            {
                case "ACCESO":
                case "PORTABILIDAD":
                    await GeneratePortabilityExportsAsync(solicitud.IdUsuario, solicitud.Folio, cancellationToken);
                    break;

                case "RECTIFICACION":
                    await ApplyRectificationAsync(solicitud, cancellationToken);
                    break;

                case "OPOSICION":
                    await ApplyOppositionToUserAsync(
                        solicitud.IdUsuario,
                        allowSecondary: false,
                        allowNotifications: false,
                        solicitud.Folio,
                        cancellationToken);
                    break;

                case "CANCELACION":
                case "REVOCACION":
                    solicitud.EstadoSolicitud = "RESUELTA";
                    solicitud.Resolucion = input.Resolucion.Trim();
                    solicitud.FechaResolucion = utcNow;
                    await _db.SaveChangesAsync(cancellationToken);
                    await ApplyCancellationAsync(solicitud.IdUsuario, officerUserId, solicitud.Folio, utcNow, cancellationToken);
                    await tx.CommitAsync(cancellationToken);
                    return (true, $"Solicitud {solicitud.Folio} resuelta: cuenta anonimizada, bloqueada y marcada INACTIVO.");
            }
        }

        solicitud.EstadoSolicitud = targetStatus;
        solicitud.Resolucion = input.Resolucion.Trim();
        solicitud.FechaResolucion = utcNow;
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return (true, $"Solicitud {solicitud.Folio} actualizada a estado {targetStatus}.");
    }

    private async Task ApplyRectificationAsync(SolicitudArco solicitud, CancellationToken cancellationToken)
    {
        var perfil = await _db.PerfilUsuario
            .FirstOrDefaultAsync(p => p.IdUsuario == solicitud.IdUsuario, cancellationToken);

        if (perfil is null)
        {
            return;
        }

        var markerIdx = solicitud.DetalleSolicitud.IndexOf(RectificationMetadataMarker, StringComparison.Ordinal);
        if (markerIdx >= 0)
        {
            var rawJson = solicitud.DetalleSolicitud[(markerIdx + RectificationMetadataMarker.Length)..].Trim();
            try
            {
                var meta = JsonSerializer.Deserialize<RectificationMetadata>(rawJson);
                if (meta is not null)
                {
                    if (!string.IsNullOrWhiteSpace(meta.Nombre)) perfil.Nombre = meta.Nombre;
                    if (!string.IsNullOrWhiteSpace(meta.ApellidoPaterno)) perfil.ApellidoPaterno = meta.ApellidoPaterno;
                    if (meta.ApellidoMaterno is not null) perfil.ApellidoMaterno = meta.ApellidoMaterno;
                    if (!string.IsNullOrWhiteSpace(meta.Pais)) perfil.Pais = meta.Pais;
                    if (!string.IsNullOrWhiteSpace(meta.Biografia)) perfil.Biografia = meta.Biografia;
                }
            }
            catch (JsonException)
            {
                // Si el detalle era libre, deja registro descriptivo en perfil
            }
        }

        perfil.Descripcion = $"Rectificado por solicitud ARCO {solicitud.Folio}";
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyOppositionToUserAsync(
        long userId,
        bool allowSecondary,
        bool allowNotifications,
        string folio,
        CancellationToken cancellationToken)
    {
        var pref = await _db.PreferenciaUsuario.FirstOrDefaultAsync(p => p.IdUsuario == userId, cancellationToken);
        if (pref is not null)
        {
            if (!allowSecondary)
            {
                pref.VisibilidadPerfil = "PRIVADO";
                pref.Descripcion = $"{OppositionDisabledTag} | Folio={folio}";
            }
            else
            {
                pref.VisibilidadPerfil = "PUBLICO";
                pref.Descripcion = $"FINALIDADES_SECUNDARIAS=AUTORIZADAS | Folio={folio}";
            }
        }

        var notifs = await _db.PreferenciaNotificacion
            .Where(n => n.IdUsuario == userId)
            .ToListAsync(cancellationToken);

        foreach (var n in notifs)
        {
            n.Habilitado = allowNotifications;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyCancellationAsync(
        long targetUserId,
        long officerUserId,
        string folio,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var user = await _db.Usuario
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.IdUsuario == targetUserId, cancellationToken);

        if (user is null)
        {
            return;
        }

        // Paso 1: Anonimización de identificadores directos respetando restricciones CHECK y UNIQUE
        user.NombreUsuario = $"anon_u{targetUserId}";
        user.Correo = $"anon_u{targetUserId}@anon.invalid";
        user.CorreoConfirmado = false;
        user.Descripcion = $"Cuenta cancelada y anonimizada por ARCO {folio}";

        var perfil = await _db.PerfilUsuario
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.IdUsuario == targetUserId, cancellationToken);
        if (perfil is not null)
        {
            perfil.Nombre = "Titular";
            perfil.ApellidoPaterno = "Anonimizado";
            perfil.ApellidoMaterno = null;
            perfil.FechaNacimiento = null;
            perfil.Pais = null;
            perfil.Biografia = null;
            perfil.Descripcion = $"Anonimizado por solicitud ARCO {folio}";
        }

        var sessions = await _db.SesionUsuario
            .Where(s => s.IdUsuario == targetUserId)
            .ToListAsync(cancellationToken);
        foreach (var s in sessions)
        {
            if (s.FechaCierre is null)
            {
                s.FechaCierre = utcNow;
            }
        }

        _db.BloqueoCuenta.Add(new BloqueoCuenta
        {
            IdUsuario = targetUserId,
            TipoBloqueo = "PERMANENTE",
            Motivo = $"Baja lógica y bloqueo definitivo por ejercicio ARCO Cancelación ({folio}) ejecutado por oficial #{officerUserId}.",
            FechaInicio = utcNow,
            FechaDesbloqueo = null
        });

        await _db.SaveChangesAsync(cancellationToken);

        // Paso 2: Baja lógica simbólica en orden hijos -> padres para no romper relaciones requeridas en ChangeTracker
        var methods = await _db.Metodo2fa.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken);
        var methodIds = methods.Select(m => m.IdMetodo2fa).ToList();
        if (methodIds.Count > 0)
        {
            foreach (var bc in await _db.CodigoRespaldo2fa.Where(x => methodIds.Contains(x.IdMetodo2fa)).ToListAsync(cancellationToken))
                _db.Remove(bc);
        }
        foreach (var m in methods) _db.Remove(m);

        foreach (var s in sessions.Where(x => x.Estatus == "ACTIVO"))
            _db.Remove(s);
        foreach (var d in await _db.DispositivoUsuario.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(d);

        foreach (var nota in await _db.Nota.Where(x => x.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(nota);
        foreach (var cita in await _db.Cita.Where(x => x.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(cita);
        foreach (var ex in await _db.EjemplarUsuario.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(ex);

        if (perfil is not null && perfil.Estatus == "ACTIVO") _db.Remove(perfil);

        var cred = await _db.CredencialUsuario.FirstOrDefaultAsync(c => c.IdUsuario == targetUserId, cancellationToken);
        if (cred is not null) _db.Remove(cred);

        var pref = await _db.PreferenciaUsuario.FirstOrDefaultAsync(p => p.IdUsuario == targetUserId, cancellationToken);
        if (pref is not null) _db.Remove(pref);

        foreach (var n in await _db.PreferenciaNotificacion.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(n);
        foreach (var ur in await _db.UsuarioRol.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(ur);
        foreach (var t in await _db.TokenRecuperacion.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(t);
        foreach (var st in await _db.Estante.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(st);
        foreach (var col in await _db.Coleccion.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(col);
        foreach (var et in await _db.Etiqueta.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(et);
        foreach (var ml in await _db.MetaLectura.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(ml);
        foreach (var hl in await _db.HabitoLectura.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(hl);
        foreach (var wl in await _db.WishlistItem.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(wl);
        foreach (var mc in await _db.MiembroClub.Where(x => x.IdUsuario == targetUserId).ToListAsync(cancellationToken))
            _db.Remove(mc);

        await _db.SaveChangesAsync(cancellationToken);

        // Desacoplar entidades retenidas (BloqueoCuenta / SolicitudArco) antes de la baja lógica del Usuario raíz
        _db.ChangeTracker.Clear();
        var userRoot = await _db.Usuario
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.IdUsuario == targetUserId, cancellationToken);
        if (userRoot is not null && userRoot.Estatus == "ACTIVO")
        {
            _db.Remove(userRoot);
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<object> BuildPersonalDataPayloadAsync(long userId, CancellationToken cancellationToken)
    {
        var user = await _db.Usuario
            .IgnoreQueryFilters()
            .Where(u => u.IdUsuario == userId)
            .Select(u => new { u.IdUsuario, u.NombreUsuario, u.Correo, u.CorreoConfirmado, u.UltimoAcceso, u.FechaCreacion, u.Estatus })
            .FirstOrDefaultAsync(cancellationToken);

        var profile = await _db.PerfilUsuario
            .IgnoreQueryFilters()
            .Where(p => p.IdUsuario == userId)
            .Select(p => new { p.Nombre, p.ApellidoPaterno, p.ApellidoMaterno, p.FechaNacimiento, p.Pais, p.Biografia, p.Estatus })
            .FirstOrDefaultAsync(cancellationToken);

        var prefs = await _db.PreferenciaUsuario
            .IgnoreQueryFilters()
            .Where(p => p.IdUsuario == userId)
            .Select(p => new { p.ZonaHoraria, p.TemaVisual, p.VisibilidadPerfil, p.Descripcion, Idioma = p.IdIdiomaNavigation.NombreIdioma })
            .FirstOrDefaultAsync(cancellationToken);

        var consents = await _db.ConsentimientoPrivacidad
            .IgnoreQueryFilters()
            .Where(c => c.IdUsuario == userId)
            .Select(c => new { Version = c.IdVersionAvisoPrivacidadNavigation.NumeroVersion, c.FechaAceptacion, c.IpAceptacion, c.Descripcion })
            .ToListAsync(cancellationToken);

        var library = await _db.EjemplarUsuario
            .IgnoreQueryFilters()
            .Where(e => e.IdUsuario == userId)
            .Select(e => new { e.IdEjemplarUsuario, Libro = e.IdEdicionNavigation.IdLibroNavigation.TituloOriginal, e.EsFavorito, e.FechaAltaBiblioteca, Estado = e.IdEstadoLecturaNavigation.NombreEstado })
            .ToListAsync(cancellationToken);

        var notes = await _db.Nota
            .IgnoreQueryFilters()
            .Where(n => n.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .Select(n => new { n.IdNota, n.TituloNota, n.Contenido, n.Capitulo, n.NumeroPagina, n.EsPrivada, n.FechaCreacion })
            .ToListAsync(cancellationToken);

        var quotes = await _db.Cita
            .IgnoreQueryFilters()
            .Where(c => c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .Select(c => new { c.IdCita, c.TextoCita, c.NumeroPagina, c.EsFavorita, c.FechaCreacion })
            .ToListAsync(cancellationToken);

        var goals = await _db.MetaLectura
            .IgnoreQueryFilters()
            .Where(m => m.IdUsuario == userId)
            .Select(m => new { m.TituloMeta, m.ValorObjetivo, m.FechaInicio, m.FechaFin, m.EstadoMeta })
            .ToListAsync(cancellationToken);

        var wishlist = await _db.WishlistItem
            .IgnoreQueryFilters()
            .Where(w => w.IdUsuario == userId)
            .Select(w => new { Libro = w.IdLibroNavigation.TituloOriginal, w.Prioridad, w.NotaDeseo, w.FechaAgregado })
            .ToListAsync(cancellationToken);

        var arcoHistory = await _db.SolicitudArco
            .IgnoreQueryFilters()
            .Where(s => s.IdUsuario == userId)
            .Select(s => new { s.Folio, Tipo = s.IdTipoSolicitudArcoNavigation.CodigoArco, s.EstadoSolicitud, s.FechaSolicitud, s.FechaResolucion })
            .ToListAsync(cancellationToken);

        return new
        {
            GeneradoEnUtc = _clock.UtcNow,
            FundamentoLegal = "Art. 16 CPEUM / Art. 22-34 LFPDPPP (Acceso y Portabilidad)",
            Usuario = user,
            Perfil = profile,
            Preferencias = prefs,
            ConsentimientosPrivacidad = consents,
            Biblioteca = library,
            Notas = notes,
            Citas = quotes,
            MetasLectura = goals,
            Wishlist = wishlist,
            SolicitudesArco = arcoHistory
        };
    }

    private static byte[] BuildPersonalDataCsvBytes(object payload)
    {
        var sb = new StringBuilder();
        sb.AppendLine("seccion,campo_o_id,valor");
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        FlattenJsonToCsv(doc.RootElement, string.Empty, sb);
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static void FlattenJsonToCsv(JsonElement elem, string prefix, StringBuilder sb)
    {
        switch (elem.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var prop in elem.EnumerateObject())
                {
                    var key = string.IsNullOrEmpty(prefix) ? prop.Name : $"{prefix}.{prop.Name}";
                    FlattenJsonToCsv(prop.Value, key, sb);
                }
                break;

            case JsonValueKind.Array:
                var idx = 0;
                foreach (var item in elem.EnumerateArray())
                {
                    FlattenJsonToCsv(item, $"{prefix}[{idx}]", sb);
                    idx++;
                }
                break;

            default:
                var val = elem.ValueKind == JsonValueKind.Null ? string.Empty : elem.ToString();
                sb.Append(CsvEscape(prefix)).Append(',').Append(CsvEscape("valor")).Append(',').AppendLine(CsvEscape(val));
                break;
        }
    }

    private static string CsvEscape(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return "\"\"";
        }
        return $"\"{raw.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ")}\"";
    }

    private async Task<VersionAvisoPrivacidad?> GetActivePrivacyEntityAsync(CancellationToken cancellationToken) =>
        await _db.VersionAvisoPrivacidad
            .OrderByDescending(v => v.EsVigente)
            .ThenByDescending(v => v.IdVersionAvisoPrivacidad)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<string> GenerateNextFolioAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"ARCO-{year}-";
        var existingFolios = await _db.SolicitudArco
            .IgnoreQueryFilters()
            .Where(s => s.Folio.StartsWith(prefix))
            .Select(s => s.Folio)
            .ToListAsync(cancellationToken);

        var maxNum = 0;
        foreach (var f in existingFolios)
        {
            var suffix = f[prefix.Length..];
            if (int.TryParse(suffix, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > maxNum)
            {
                maxNum = parsed;
            }
        }

        return $"{prefix}{maxNum + 1:D4}";
    }

    private ArcoRequestSummaryViewModel MapSummary(SolicitudArco s)
    {
        var plazo = s.IdTipoSolicitudArcoNavigation?.PlazoDiasHabiles ?? 20;
        var detalleLimpio = s.DetalleSolicitud;
        var idx = detalleLimpio.IndexOf(RectificationMetadataMarker, StringComparison.Ordinal);
        if (idx >= 0)
        {
            detalleLimpio = detalleLimpio[..idx].Trim();
        }

        return new ArcoRequestSummaryViewModel
        {
            IdSolicitudArco = s.IdSolicitudArco,
            Folio = s.Folio,
            CodigoArco = s.IdTipoSolicitudArcoNavigation?.CodigoArco ?? "ARCO",
            NombreTipo = s.IdTipoSolicitudArcoNavigation?.NombreTipo ?? "Solicitud ARCO",
            EstadoSolicitud = s.EstadoSolicitud,
            DetalleSolicitud = detalleLimpio,
            Resolucion = s.Resolucion,
            FechaSolicitud = s.FechaSolicitud,
            PlazoDiasHabiles = plazo,
            FechaLimiteHabil = CalculateBusinessDeadline(s.FechaSolicitud, plazo),
            FechaResolucion = s.FechaResolucion,
            SolicitanteUsuario = s.IdUsuarioNavigation?.NombreUsuario ?? $"Usuario #{s.IdUsuario}",
            SolicitanteCorreo = s.IdUsuarioNavigation?.Correo ?? string.Empty
        };
    }

    private string GetExportsDirectory() =>
        Path.Combine(_env.ContentRootPath, "App_Data", "Exports");

    private static bool HasRectificationFields(SubmitArcoInputModel input) =>
        !string.IsNullOrWhiteSpace(input.RectificarNombre) ||
        !string.IsNullOrWhiteSpace(input.RectificarApellidoPaterno) ||
        input.RectificarApellidoMaterno is not null ||
        !string.IsNullOrWhiteSpace(input.RectificarPais) ||
        !string.IsNullOrWhiteSpace(input.RectificarBiografia);

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string IncrementSuggestedVersion(string current)
    {
        var parts = current.Split('.');
        if (parts.Length >= 2 && int.TryParse(parts[^1], out var minor))
        {
            parts[^1] = (minor + 1).ToString(CultureInfo.InvariantCulture);
            return string.Join('.', parts);
        }
        return $"{current}.1";
    }
}
