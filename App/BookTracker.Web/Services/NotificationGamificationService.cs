using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Community;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public interface INotificationGamificationService
{
    Task<NotificationsGamificationDashboardViewModel> GetDashboardAsync(long userId, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateReminderAsync(long userId, long? idHabito, long? idMeta, long idCanal, TimeOnly hora, string frecuencia, CancellationToken cancellationToken = default);
    Task<ServiceResult> ToggleReminderAsync(long userId, long idRecordatorio, CancellationToken cancellationToken = default);
    Task<ServiceResult> SetPreferenceAsync(long userId, long idCanal, long idTipoEvento, bool habilitado, CancellationToken cancellationToken = default);
    Task<ServiceResult> EmitNotificationAsync(long userId, string codigoEvento, string codigoCanal, string titulo, string mensaje, CancellationToken cancellationToken = default);
    Task<ServiceResult> MarkNotificationReadAsync(long userId, long idNotificacion, CancellationToken cancellationToken = default);
    Task<ServiceResult> EvaluateAndAwardAchievementsAsync(long userId, CancellationToken cancellationToken = default);
}

public sealed class NotificationGamificationService : INotificationGamificationService
{
    private readonly BookTrackerContext _db;
    private readonly IClock _clock;

    public NotificationGamificationService(BookTrackerContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<NotificationsGamificationDashboardViewModel> GetDashboardAsync(long userId, CancellationToken cancellationToken = default)
    {
        var habitos = await _db.HabitoLectura
            .AsNoTracking()
            .Where(h => h.IdUsuario == userId)
            .OrderBy(h => h.NombreHabito)
            .ToListAsync(cancellationToken);

        var metas = await _db.MetaLectura
            .AsNoTracking()
            .Where(m => m.IdUsuario == userId)
            .OrderBy(m => m.TituloMeta)
            .ToListAsync(cancellationToken);

        var habitIds = habitos.Select(h => h.IdHabitoLectura).ToList();
        var metaIds = metas.Select(m => m.IdMetaLectura).ToList();

        var recordatorios = await _db.Recordatorio
            .AsNoTracking()
            .Include(r => r.IdHabitoLecturaNavigation)
            .Include(r => r.IdMetaLecturaNavigation)
            .Include(r => r.IdCanalNotificacionNavigation)
            .Where(r =>
                (r.IdHabitoLectura.HasValue && habitIds.Contains(r.IdHabitoLectura.Value)) ||
                (r.IdMetaLectura.HasValue && metaIds.Contains(r.IdMetaLectura.Value)))
            .OrderBy(r => r.HoraRecordatorio)
            .Select(r => new ReminderCardViewModel
            {
                IdRecordatorio = r.IdRecordatorio,
                ObjetivoNombre = r.IdHabitoLecturaNavigation != null
                    ? $"Hábito: {r.IdHabitoLecturaNavigation.NombreHabito}"
                    : $"Meta: {r.IdMetaLecturaNavigation!.TituloMeta}",
                Canal = r.IdCanalNotificacionNavigation.NombreCanal,
                Hora = r.HoraRecordatorio,
                Frecuencia = r.Frecuencia,
                Activo = r.ActivoRecordatorio
            })
            .ToListAsync(cancellationToken);

        var preferencias = await _db.PreferenciaNotificacion
            .AsNoTracking()
            .Include(p => p.IdCanalNotificacionNavigation)
            .Include(p => p.IdTipoEventoNotificacionNavigation)
            .Where(p => p.IdUsuario == userId)
            .OrderBy(p => p.IdCanalNotificacion)
            .ThenBy(p => p.IdTipoEventoNotificacion)
            .Select(p => new NotificationPreferenceRowViewModel
            {
                IdCanalNotificacion = p.IdCanalNotificacion,
                CanalNombre = p.IdCanalNotificacionNavigation.NombreCanal,
                IdTipoEventoNotificacion = p.IdTipoEventoNotificacion,
                EventoNombre = p.IdTipoEventoNotificacionNavigation.NombreEvento,
                Habilitado = p.Habilitado
            })
            .ToListAsync(cancellationToken);

        var notificaciones = await _db.Notificacion
            .AsNoTracking()
            .Include(n => n.IdCanalNotificacionNavigation)
            .Include(n => n.IdTipoEventoNotificacionNavigation)
            .Where(n => n.IdUsuario == userId)
            .OrderByDescending(n => n.FechaEnvio)
            .Take(30)
            .Select(n => new NotificationItemViewModel
            {
                IdNotificacion = n.IdNotificacion,
                Titulo = n.Titulo,
                Mensaje = n.Mensaje,
                Canal = n.IdCanalNotificacionNavigation.NombreCanal,
                Evento = n.IdTipoEventoNotificacionNavigation.NombreEvento,
                Leida = n.Leida,
                FechaEnvio = n.FechaEnvio,
                FechaLectura = n.FechaLectura
            })
            .ToListAsync(cancellationToken);

        var totalPuntos = await _db.MovimientoPuntos
            .AsNoTracking()
            .Where(mp => mp.IdUsuario == userId)
            .SumAsync(mp => (int?)mp.CantidadPuntos, cancellationToken) ?? 0;

        var niveles = await _db.NivelLector
            .AsNoTracking()
            .OrderBy(n => n.NumeroNivel)
            .ToListAsync(cancellationToken);

        var nivelActual = niveles.FirstOrDefault(n => totalPuntos >= n.PuntosMinimos && totalPuntos <= n.PuntosMaximos)
                          ?? niveles.LastOrDefault();

        var span = nivelActual is null ? 1 : Math.Max(1, nivelActual.PuntosMaximos - nivelActual.PuntosMinimos + 1);
        var pctNivel = nivelActual is null
            ? 0
            : Math.Clamp((int)Math.Round((totalPuntos - nivelActual.PuntosMinimos) * 100.0 / span), 0, 100);

        var unlocked = await _db.LogroUsuario
            .AsNoTracking()
            .Where(lu => lu.IdUsuario == userId)
            .ToDictionaryAsync(lu => lu.IdLogro, lu => lu.FechaObtencion, cancellationToken);

        var logros = await _db.Logro
            .AsNoTracking()
            .OrderBy(l => l.IdLogro)
            .Select(l => new AchievementCardViewModel
            {
                IdLogro = l.IdLogro,
                Codigo = l.CodigoLogro,
                Nombre = l.NombreLogro,
                Criterio = l.CriterioObtencion,
                Puntos = l.PuntosRecompensa,
                Obtenido = unlocked.ContainsKey(l.IdLogro),
                FechaObtencion = unlocked.GetValueOrDefault(l.IdLogro)
            })
            .ToListAsync(cancellationToken);

        var movimientos = await _db.MovimientoPuntos
            .AsNoTracking()
            .Where(mp => mp.IdUsuario == userId)
            .OrderByDescending(mp => mp.FechaMovimiento)
            .Take(20)
            .Select(mp => new PointsMovementRowViewModel
            {
                IdMovimientoPuntos = mp.IdMovimientoPuntos,
                TipoMovimiento = mp.TipoMovimiento,
                CantidadPuntos = mp.CantidadPuntos,
                Motivo = mp.Motivo,
                FechaMovimiento = mp.FechaMovimiento
            })
            .ToListAsync(cancellationToken);

        var canales = await _db.CanalNotificacion
            .AsNoTracking()
            .OrderBy(c => c.IdCanalNotificacion)
            .Select(c => new SelectListItem(c.NombreCanal, c.IdCanalNotificacion.ToString()))
            .ToListAsync(cancellationToken);

        var tiposEvento = await _db.TipoEventoNotificacion
            .AsNoTracking()
            .OrderBy(t => t.IdTipoEventoNotificacion)
            .Select(t => new SelectListItem(t.NombreEvento, t.IdTipoEventoNotificacion.ToString()))
            .ToListAsync(cancellationToken);

        return new NotificationsGamificationDashboardViewModel
        {
            TotalPuntos = totalPuntos,
            NivelActualNombre = nivelActual?.NombreNivel ?? "Aprendiz",
            NivelActualNumero = nivelActual?.NumeroNivel ?? 1,
            NivelPuntosMin = nivelActual?.PuntosMinimos ?? 0,
            NivelPuntosMax = nivelActual?.PuntosMaximos ?? 199,
            ProgresoNivelPorcentaje = pctNivel,
            NoLeidasCount = notificaciones.Count(n => !n.Leida),
            Recordatorios = recordatorios,
            Preferencias = preferencias,
            Notificaciones = notificaciones,
            Logros = logros,
            MovimientosPuntos = movimientos,
            Habitos = habitos.Select(h => new SelectListItem(h.NombreHabito, h.IdHabitoLectura.ToString())).ToList(),
            Metas = metas.Select(m => new SelectListItem(m.TituloMeta, m.IdMetaLectura.ToString())).ToList(),
            Canales = canales,
            TiposEvento = tiposEvento
        };
    }

    public async Task<ServiceResult> CreateReminderAsync(
        long userId,
        long? idHabito,
        long? idMeta,
        long idCanal,
        TimeOnly hora,
        string frecuencia,
        CancellationToken cancellationToken = default)
    {
        if (!idHabito.HasValue && !idMeta.HasValue)
        {
            return new ServiceResult(false, "Selecciona un hábito o una meta para programar el recordatorio.");
        }

        if (idHabito.HasValue && !await _db.HabitoLectura.AnyAsync(h => h.IdHabitoLectura == idHabito.Value && h.IdUsuario == userId, cancellationToken))
        {
            return new ServiceResult(false, "Hábito no válido para tu usuario.");
        }

        if (idMeta.HasValue && !await _db.MetaLectura.AnyAsync(m => m.IdMetaLectura == idMeta.Value && m.IdUsuario == userId, cancellationToken))
        {
            return new ServiceResult(false, "Meta no válida para tu usuario.");
        }

        var rec = new Recordatorio
        {
            IdHabitoLectura = idHabito,
            IdMetaLectura = idMeta,
            IdCanalNotificacion = idCanal,
            HoraRecordatorio = hora,
            Frecuencia = string.IsNullOrWhiteSpace(frecuencia) ? "DIARIO" : frecuencia.Trim().ToUpperInvariant(),
            ActivoRecordatorio = true
        };
        _db.Recordatorio.Add(rec);
        await _db.SaveChangesAsync(cancellationToken);

        return new ServiceResult(true, $"Recordatorio programado ({rec.Frecuencia} {rec.HoraRecordatorio:HH\\:mm}).", rec.IdRecordatorio);
    }

    public async Task<ServiceResult> ToggleReminderAsync(long userId, long idRecordatorio, CancellationToken cancellationToken = default)
    {
        var rec = await _db.Recordatorio
            .Include(r => r.IdHabitoLecturaNavigation)
            .Include(r => r.IdMetaLecturaNavigation)
            .FirstOrDefaultAsync(r => r.IdRecordatorio == idRecordatorio, cancellationToken);

        var ownsHabit = rec?.IdHabitoLecturaNavigation?.IdUsuario == userId;
        var ownsMeta = rec?.IdMetaLecturaNavigation?.IdUsuario == userId;
        if (rec is null || (!ownsHabit && !ownsMeta))
        {
            return new ServiceResult(false, "Recordatorio no encontrado.");
        }

        rec.ActivoRecordatorio = !rec.ActivoRecordatorio;
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Recordatorio {(rec.ActivoRecordatorio ? "activado" : "pausado")}.");
    }

    public async Task<ServiceResult> SetPreferenceAsync(
        long userId,
        long idCanal,
        long idTipoEvento,
        bool habilitado,
        CancellationToken cancellationToken = default)
    {
        var pref = await _db.PreferenciaNotificacion
            .FirstOrDefaultAsync(p => p.IdUsuario == userId &&
                                      p.IdCanalNotificacion == idCanal &&
                                      p.IdTipoEventoNotificacion == idTipoEvento, cancellationToken);

        if (pref is null)
        {
            pref = new PreferenciaNotificacion
            {
                IdUsuario = userId,
                IdCanalNotificacion = idCanal,
                IdTipoEventoNotificacion = idTipoEvento,
                Habilitado = habilitado
            };
            _db.PreferenciaNotificacion.Add(pref);
        }
        else
        {
            pref.Habilitado = habilitado;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Preferencia actualizada ({(habilitado ? "Habilitada" : "Deshabilitada")}).");
    }

    public async Task<ServiceResult> EmitNotificationAsync(
        long userId,
        string codigoEvento,
        string codigoCanal,
        string titulo,
        string mensaje,
        CancellationToken cancellationToken = default)
    {
        var canal = await _db.CanalNotificacion.FirstOrDefaultAsync(c => c.CodigoCanal == codigoCanal, cancellationToken)
                    ?? await _db.CanalNotificacion.OrderBy(c => c.IdCanalNotificacion).FirstAsync(cancellationToken);
        var evento = await _db.TipoEventoNotificacion.FirstOrDefaultAsync(e => e.CodigoEvento == codigoEvento, cancellationToken)
                     ?? await _db.TipoEventoNotificacion.OrderBy(e => e.IdTipoEventoNotificacion).FirstAsync(cancellationToken);

        var prefDisabled = await _db.PreferenciaNotificacion
            .AnyAsync(p => p.IdUsuario == userId &&
                           p.IdCanalNotificacion == canal.IdCanalNotificacion &&
                           p.IdTipoEventoNotificacion == evento.IdTipoEventoNotificacion &&
                           !p.Habilitado, cancellationToken);
        if (prefDisabled)
        {
            return new ServiceResult(true, "Notificación omitida según preferencia del usuario.");
        }

        var notif = new Notificacion
        {
            IdUsuario = userId,
            IdCanalNotificacion = canal.IdCanalNotificacion,
            IdTipoEventoNotificacion = evento.IdTipoEventoNotificacion,
            Titulo = titulo.Trim(),
            Mensaje = mensaje.Trim(),
            Leida = false,
            FechaEnvio = _clock.UtcNow
        };
        _db.Notificacion.Add(notif);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Notificación emitida.", notif.IdNotificacion);
    }

    public async Task<ServiceResult> MarkNotificationReadAsync(long userId, long idNotificacion, CancellationToken cancellationToken = default)
    {
        var notif = await _db.Notificacion
            .FirstOrDefaultAsync(n => n.IdNotificacion == idNotificacion && n.IdUsuario == userId, cancellationToken);
        if (notif is null)
        {
            return new ServiceResult(false, "Notificación no encontrada.");
        }

        if (!notif.Leida)
        {
            notif.Leida = true;
            notif.FechaLectura = _clock.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return new ServiceResult(true, "Notificación marcada como leída.");
    }

    public async Task<ServiceResult> EvaluateAndAwardAchievementsAsync(long userId, CancellationToken cancellationToken = default)
    {
        var utcNow = _clock.UtcNow;
        var ownedCodes = await _db.LogroUsuario
            .AsNoTracking()
            .Where(lu => lu.IdUsuario == userId)
            .Select(lu => lu.IdLogroNavigation.CodigoLogro)
            .ToHashSetAsync(cancellationToken);

        var allAchievements = await _db.Logro.ToDictionaryAsync(l => l.CodigoLogro, cancellationToken);
        var awardedCount = 0;

        // Evaluar hitos reales desde BD (PRIMER_LIBRO, RACHA_14, CRITICO_PRO, ANFITRION_CLUB, MARATON_500, MULTIFORMATO)
        var completedCycles = await _db.CicloLectura
            .CountAsync(c => c.IdEjemplarUsuarioNavigation.IdUsuario == userId && c.EstadoCiclo == "COMPLETADO", cancellationToken);
        var maxStreak = await _db.RachaLectura
            .Where(r => r.IdHabitoLecturaNavigation.IdUsuario == userId)
            .MaxAsync(r => (int?)r.DiasConsecutivos, cancellationToken) ?? 0;
        var reviewCount = await _db.Resena
            .CountAsync(r => r.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId, cancellationToken);
        var clubsCreated = await _db.ClubLectura
            .CountAsync(c => c.IdUsuario == userId, cancellationToken);
        var totalPages = await _db.SesionLectura
            .Where(s => s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .SumAsync(s => (int?)(s.PaginaFin - s.PaginaInicio), cancellationToken) ?? 0;
        var distinctFormats = await _db.EjemplarUsuario
            .Where(e => e.IdUsuario == userId)
            .Select(e => e.IdEdicionNavigation.IdFormatoLibro)
            .Distinct()
            .CountAsync(cancellationToken);

        var candidates = new List<(string Code, bool Condition)>
        {
            ("PRIMER_LIBRO", completedCycles >= 1),
            ("RACHA_14", maxStreak >= 14),
            ("CRITICO_PRO", reviewCount >= 1),
            ("ANFITRION_CLUB", clubsCreated >= 1),
            ("MARATON_500", totalPages >= 500),
            ("MULTIFORMATO", distinctFormats >= 2)
        };

        foreach (var (code, condition) in candidates)
        {
            if (!condition || ownedCodes.Contains(code) || !allAchievements.TryGetValue(code, out var logro))
            {
                continue;
            }

            _db.LogroUsuario.Add(new LogroUsuario
            {
                IdUsuario = userId,
                IdLogro = logro.IdLogro,
                FechaObtencion = utcNow,
                Descripcion = "Evaluado automáticamente por motor de gamificación B6"
            });
            _db.MovimientoPuntos.Add(new MovimientoPuntos
            {
                IdUsuario = userId,
                IdLogro = logro.IdLogro,
                TipoMovimiento = "GANANCIA",
                CantidadPuntos = logro.PuntosRecompensa,
                Motivo = $"Logro {logro.NombreLogro} desbloqueado",
                FechaMovimiento = utcNow
            });
            awardedCount++;
        }

        if (awardedCount > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
            await EmitNotificationAsync(
                userId,
                "LOGRO_OBTENIDO",
                "APP",
                "¡Nuevo logro desbloqueado!",
                $"Has desbloqueado {awardedCount} logro(s) nuevo(s) en tu perfil lector.",
                cancellationToken);
        }

        return new ServiceResult(true, awardedCount > 0
            ? $"Se desbloquearon {awardedCount} logro(s) nuevo(s)."
            : "No hay nuevos logros pendientes de desbloqueo con tu avance actual.");
    }
}
