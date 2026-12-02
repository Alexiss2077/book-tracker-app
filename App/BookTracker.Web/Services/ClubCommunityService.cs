using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Community;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public interface IClubCommunityService
{
    Task<ClubsCommunityDashboardViewModel> GetDashboardAsync(long viewerUserId, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateClubAsync(long userId, string nombreClub, string privacidad, int limiteMiembros, string? descripcion, CancellationToken cancellationToken = default);
    Task<ServiceResult> JoinClubAsync(long userId, long idClubLectura, CancellationToken cancellationToken = default);
    Task<ServiceResult> LeaveClubAsync(long userId, long idClubLectura, CancellationToken cancellationToken = default);
    Task<ServiceResult> AssignClubBookAsync(long actorUserId, long idClubLectura, long idLibro, CancellationToken cancellationToken = default);
    Task<MeetingScheduleResult> ScheduleMeetingAsync(long actorUserId, ScheduleMeetingRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> ConfirmAttendanceAsync(long userId, long idReunionClub, string estadoAsistencia, CancellationToken cancellationToken = default);
    Task<ServiceResult> PostClubMessageAsync(long userId, long idClubLectura, string contenido, CancellationToken cancellationToken = default);
    Task<ServiceResult> ModerateClubMessageAsync(long actorUserId, bool canModerateAll, long idMensajeClub, CancellationToken cancellationToken = default);

    Task<ServiceResult> FollowUserAsync(long followerId, long followedId, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateChallengeAsync(long userId, string nombreReto, int metaLibros, DateOnly fechaInicio, DateOnly fechaFin, CancellationToken cancellationToken = default);
    Task<ServiceResult> JoinOrUpdateChallengeAsync(long userId, long idRetoLectura, int? nuevoAvance, CancellationToken cancellationToken = default);
    Task<ServiceResult> RecommendBookAsync(long senderId, long receiverId, long idLibro, string? mensaje, CancellationToken cancellationToken = default);
    Task<ServiceResult> MarkRecommendationSeenAsync(long receiverId, long idRecomendacionLibro, CancellationToken cancellationToken = default);
}

public sealed class ClubCommunityService : IClubCommunityService
{
    private static readonly HashSet<string> ModeratorRoles = new(StringComparer.Ordinal) { "FUNDADOR", "MODERADOR" };
    private static readonly HashSet<string> AllowedPrivacies = new(StringComparer.Ordinal) { "PUBLICO", "PRIVADO", "AMIGOS" };
    private static readonly HashSet<string> AllowedAttendances = new(StringComparer.Ordinal) { "CONFIRMADA", "ASISTIO", "AUSENTE" };

    private readonly BookTrackerContext _db;
    private readonly IClock _clock;
    private readonly ISimulatedEmailService _email;

    public ClubCommunityService(BookTrackerContext db, IClock clock, ISimulatedEmailService email)
    {
        _db = db;
        _clock = clock;
        _email = email;
    }

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => BookTracker.Web.Infrastructure.MexicoTime.ToUtc(value) // datetime-local del formulario: hora del centro de México
    };

    public async Task<ClubsCommunityDashboardViewModel> GetDashboardAsync(long viewerUserId, CancellationToken cancellationToken = default)
    {
        var followingIds = await _db.SeguimientoUsuario
            .AsNoTracking()
            .Where(s => s.IdUsuarioSeguidor == viewerUserId)
            .Select(s => s.IdUsuarioSeguido)
            .ToListAsync(cancellationToken);

        var clubesRaw = await _db.ClubLectura
            .AsNoTracking()
            .Include(c => c.MiembroClub)
                .ThenInclude(m => m.IdRolClubNavigation)
            .Include(c => c.LibroClub)
                .ThenInclude(lc => lc.IdLibroNavigation)
            .Include(c => c.ReunionClub)
                .ThenInclude(r => r.AsistenciaReunion)
            .Include(c => c.MensajeClub)
                .ThenInclude(m => m.IdUsuarioNavigation)
            .Where(c =>
                c.Privacidad == "PUBLICO" ||
                c.MiembroClub.Any(m => m.IdUsuario == viewerUserId) ||
                (c.Privacidad == "AMIGOS" && followingIds.Contains(c.IdUsuario)))
            .OrderByDescending(c => c.IdClubLectura)
            .Take(20)
            .ToListAsync(cancellationToken);

        var clubes = clubesRaw.Select(c =>
        {
            var myMember = c.MiembroClub.FirstOrDefault(m => m.IdUsuario == viewerUserId);
            var roleCode = myMember?.IdRolClubNavigation.CodigoRolClub;
            var canModerate = roleCode is not null && ModeratorRoles.Contains(roleCode);
            var activeBook = c.LibroClub.OrderByDescending(lc => lc.FechaInicioLectura).ThenByDescending(lc => lc.IdLibroClub).FirstOrDefault();

            return new ClubCardViewModel
            {
                IdClubLectura = c.IdClubLectura,
                NombreClub = c.NombreClub,
                Privacidad = c.Privacidad,
                LimiteMiembros = c.LimiteMiembros,
                TotalMiembros = c.MiembroClub.Count,
                EsMiembro = myMember is not null,
                MiRolCodigo = roleCode,
                PuedeConvocarReuniones = canModerate,
                LibroActual = activeBook?.IdLibroNavigation.TituloOriginal,
                LibroClubActualId = activeBook?.IdLibroClub,
                Reuniones = c.ReunionClub
                    .OrderByDescending(r => r.FechaReunion)
                    .Take(5)
                    .Select(r => new ClubMeetingCardViewModel
                    {
                        IdReunionClub = r.IdReunionClub,
                        TituloReunion = r.TituloReunion,
                        FechaReunion = r.FechaReunion,
                        Modalidad = r.Modalidad,
                        EnlaceOLugar = r.EnlaceOLugar,
                        TotalConfirmados = r.AsistenciaReunion.Count(a => a.EstadoAsistencia is "CONFIRMADA" or "ASISTIO"),
                        MiAsistencia = myMember is null
                            ? null
                            : r.AsistenciaReunion.FirstOrDefault(a => a.IdMiembroClub == myMember.IdMiembroClub)?.EstadoAsistencia
                    })
                    .ToList(),
                Mensajes = c.MensajeClub
                    .OrderByDescending(m => m.FechaPublicacion)
                    .Take(10)
                    .Select(m => new ClubMessageRowViewModel
                    {
                        IdMensajeClub = m.IdMensajeClub,
                        Autor = m.IdUsuarioNavigation.NombreUsuario,
                        Contenido = m.ContenidoMensaje,
                        FechaPublicacion = m.FechaPublicacion,
                        PuedeModerar = canModerate || m.IdUsuario == viewerUserId
                    })
                    .ToList()
            };
        }).ToList();

        var retosRaw = await _db.RetoLectura
            .AsNoTracking()
            .Include(r => r.ParticipanteReto)
            .OrderByDescending(r => r.FechaFin)
            .Take(15)
            .ToListAsync(cancellationToken);

        var retos = retosRaw.Select(r =>
        {
            var myPart = r.ParticipanteReto.FirstOrDefault(p => p.IdUsuario == viewerUserId);
            return new ReadingChallengeCardViewModel
            {
                IdRetoLectura = r.IdRetoLectura,
                NombreReto = r.NombreReto,
                MetaLibros = r.MetaLibros,
                FechaInicio = r.FechaInicio,
                FechaFin = r.FechaFin,
                Participando = myPart is not null,
                AvanceLibros = myPart?.AvanceLibros ?? 0,
                Completado = myPart?.Completado ?? false,
                TotalParticipantes = r.ParticipanteReto.Count
            };
        }).ToList();

        var recomendaciones = await _db.RecomendacionLibro
            .AsNoTracking()
            .Include(r => r.IdUsuarioEmisorNavigation)
            .Include(r => r.IdUsuarioReceptorNavigation)
            .Include(r => r.IdLibroNavigation)
            .Where(r => r.IdUsuarioEmisor == viewerUserId || r.IdUsuarioReceptor == viewerUserId)
            .OrderByDescending(r => r.FechaRecomendacion)
            .Take(20)
            .Select(r => new BookRecommendationRowViewModel
            {
                IdRecomendacionLibro = r.IdRecomendacionLibro,
                Emisor = r.IdUsuarioEmisorNavigation.NombreUsuario,
                Receptor = r.IdUsuarioReceptorNavigation.NombreUsuario,
                TituloLibro = r.IdLibroNavigation.TituloOriginal,
                Mensaje = r.MensajeRecomendacion,
                Vista = r.Vista,
                EsRecibida = r.IdUsuarioReceptor == viewerUserId,
                FechaRecomendacion = r.FechaRecomendacion
            })
            .ToListAsync(cancellationToken);

        var siguiendo = await _db.SeguimientoUsuario
            .AsNoTracking()
            .Where(s => s.IdUsuarioSeguidor == viewerUserId)
            .Select(s => s.IdUsuarioSeguidoNavigation.NombreUsuario)
            .OrderBy(n => n)
            .ToListAsync(cancellationToken);

        var libros = await _db.Libro
            .AsNoTracking()
            .OrderBy(l => l.TituloOriginal)
            .Select(l => new SelectListItem(l.TituloOriginal, l.IdLibro.ToString()))
            .ToListAsync(cancellationToken);

        var otrosUsuarios = await _db.Usuario
            .AsNoTracking()
            .Where(u => u.IdUsuario != viewerUserId)
            .OrderBy(u => u.NombreUsuario)
            .Select(u => new SelectListItem(u.NombreUsuario, u.IdUsuario.ToString()))
            .ToListAsync(cancellationToken);

        return new ClubsCommunityDashboardViewModel
        {
            Clubes = clubes,
            Retos = retos,
            Recomendaciones = recomendaciones,
            Siguiendo = siguiendo,
            Libros = libros,
            OtrosUsuarios = otrosUsuarios
        };
    }

    public async Task<ServiceResult> CreateClubAsync(
        long userId,
        string nombreClub,
        string privacidad,
        int limiteMiembros,
        string? descripcion,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreClub))
        {
            return new ServiceResult(false, "El nombre del club es obligatorio.");
        }

        var normalized = nombreClub.Trim();
        if (await _db.ClubLectura.IgnoreQueryFilters().AnyAsync(c => c.NombreClub == normalized, cancellationToken))
        {
            return new ServiceResult(false, $"Ya existe un club llamado '{normalized}'.");
        }

        var priv = string.IsNullOrWhiteSpace(privacidad) ? "PUBLICO" : privacidad.Trim().ToUpperInvariant();
        if (!AllowedPrivacies.Contains(priv)) priv = "PUBLICO";

        var founderRole = await _db.RolClub.FirstAsync(r => r.CodigoRolClub == "FUNDADOR", cancellationToken);

        var club = new ClubLectura
        {
            IdUsuario = userId,
            NombreClub = normalized,
            Privacidad = priv,
            LimiteMiembros = Math.Max(2, limiteMiembros),
            Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim()
        };
        _db.ClubLectura.Add(club);
        await _db.SaveChangesAsync(cancellationToken);

        _db.MiembroClub.Add(new MiembroClub
        {
            IdClubLectura = club.IdClubLectura,
            IdUsuario = userId,
            IdRolClub = founderRole.IdRolClub,
            FechaIngreso = _clock.UtcNow,
            Descripcion = "Fundador del club"
        });
        await _db.SaveChangesAsync(cancellationToken);

        return new ServiceResult(true, $"Club '{club.NombreClub}' creado con rol FUNDADOR.", club.IdClubLectura);
    }

    public async Task<ServiceResult> JoinClubAsync(long userId, long idClubLectura, CancellationToken cancellationToken = default)
    {
        var club = await _db.ClubLectura
            .Include(c => c.MiembroClub)
            .FirstOrDefaultAsync(c => c.IdClubLectura == idClubLectura, cancellationToken);
        if (club is null) return new ServiceResult(false, "Club no encontrado.");

        if (club.MiembroClub.Any(m => m.IdUsuario == userId))
        {
            return new ServiceResult(true, "Ya eres miembro de este club.");
        }

        if (!string.Equals(club.Privacidad, "PUBLICO", StringComparison.OrdinalIgnoreCase))
        {
            return new ServiceResult(false, "Este club es privado; solo puedes unirte mediante invitación.");
        }

        if (club.MiembroClub.Count >= club.LimiteMiembros)
        {
            return new ServiceResult(false, "El club alcanzó su límite de miembros.");
        }

        var miembroRole = await _db.RolClub.FirstAsync(r => r.CodigoRolClub == "MIEMBRO", cancellationToken);
        _db.MiembroClub.Add(new MiembroClub
        {
            IdClubLectura = idClubLectura,
            IdUsuario = userId,
            IdRolClub = miembroRole.IdRolClub,
            FechaIngreso = _clock.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Te uniste al club '{club.NombreClub}'.");
    }

    public async Task<ServiceResult> LeaveClubAsync(long userId, long idClubLectura, CancellationToken cancellationToken = default)
    {
        var membership = await _db.MiembroClub
            .FirstOrDefaultAsync(m => m.IdClubLectura == idClubLectura && m.IdUsuario == userId, cancellationToken);
        if (membership is null) return new ServiceResult(false, "No perteneces a este club.");

        _db.MiembroClub.Remove(membership);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Membresía finalizada (baja lógica INACTIVO).");
    }

    public async Task<ServiceResult> AssignClubBookAsync(long actorUserId, long idClubLectura, long idLibro, CancellationToken cancellationToken = default)
    {
        var member = await _db.MiembroClub
            .Include(m => m.IdRolClubNavigation)
            .FirstOrDefaultAsync(m => m.IdClubLectura == idClubLectura && m.IdUsuario == actorUserId, cancellationToken);
        if (member is null || !ModeratorRoles.Contains(member.IdRolClubNavigation.CodigoRolClub))
        {
            return new ServiceResult(false, "Solo FUNDADOR o MODERADOR pueden asignar el libro del periodo.");
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow);
        var lc = new LibroClub
        {
            IdClubLectura = idClubLectura,
            IdLibro = idLibro,
            FechaInicioLectura = today,
            FechaFinLectura = today.AddDays(30),
            EstadoLecturaClub = "EN_LECTURA"
        };
        _db.LibroClub.Add(lc);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Libro del periodo asignado al club.", lc.IdLibroClub);
    }

    public async Task<MeetingScheduleResult> ScheduleMeetingAsync(
        long actorUserId,
        ScheduleMeetingRequest request,
        CancellationToken cancellationToken = default)
    {
        var member = await _db.MiembroClub
            .Include(m => m.IdRolClubNavigation)
            .FirstOrDefaultAsync(m => m.IdClubLectura == request.IdClubLectura && m.IdUsuario == actorUserId, cancellationToken);

        if (member is null || !ModeratorRoles.Contains(member.IdRolClubNavigation.CodigoRolClub))
        {
            return new MeetingScheduleResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status403Forbidden,
                Message = "No cuenta con privilegios para convocar reuniones"
            };
        }

        var utcNow = _clock.UtcNow;
        var fechaReunionUtc = EnsureUtc(request.FechaReunion);
        if (fechaReunionUtc < utcNow.AddMinutes(-5))
        {
            return new MeetingScheduleResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status422UnprocessableEntity,
                Message = "La fecha y hora de la reunión debe ser futura."
            };
        }

        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);

        var reunion = new ReunionClub
        {
            IdClubLectura = request.IdClubLectura,
            IdLibroClub = request.IdLibroClub,
            TituloReunion = request.TituloReunion.Trim(),
            FechaReunion = fechaReunionUtc,
            Modalidad = string.IsNullOrWhiteSpace(request.Modalidad) ? "VIRTUAL" : request.Modalidad.Trim().ToUpperInvariant(),
            EnlaceOLugar = string.IsNullOrWhiteSpace(request.EnlaceOLugar) ? null : request.EnlaceOLugar.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim()
        };
        _db.ReunionClub.Add(reunion);
        await _db.SaveChangesAsync(cancellationToken);

        _db.AuditoriaTransaccion.Add(new AuditoriaTransaccion
        {
            IdUsuario = actorUserId,
            NombreTabla = "reunion_club",
            IdRegistroAfectado = reunion.IdReunionClub,
            TipoOperacion = "INSERT",
            FechaOperacion = utcNow,
            Descripcion = $"Reunión S05 '{reunion.TituloReunion}' programada en club #{request.IdClubLectura}"
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        // Despacho de notificaciones a todos los miembros activos + SMTP simulado (S05 paso 4)
        var members = await _db.MiembroClub
            .AsNoTracking()
            .Include(m => m.IdUsuarioNavigation)
            .Where(m => m.IdClubLectura == request.IdClubLectura)
            .ToListAsync(cancellationToken);

        var appCanal = await _db.CanalNotificacion.FirstOrDefaultAsync(c => c.CodigoCanal == "APP", cancellationToken)
                       ?? await _db.CanalNotificacion.OrderBy(c => c.IdCanalNotificacion).FirstAsync(cancellationToken);
        var emailCanal = await _db.CanalNotificacion.FirstOrDefaultAsync(c => c.CodigoCanal == "EMAIL", cancellationToken);
        var meetingEvent = await _db.TipoEventoNotificacion.FirstOrDefaultAsync(e => e.CodigoEvento == "REUNION_CLUB", cancellationToken)
                           ?? await _db.TipoEventoNotificacion.OrderBy(e => e.IdTipoEventoNotificacion).FirstAsync(cancellationToken);

        foreach (var m in members)
        {
            _db.Notificacion.Add(new Notificacion
            {
                IdUsuario = m.IdUsuario,
                IdCanalNotificacion = appCanal.IdCanalNotificacion,
                IdTipoEventoNotificacion = meetingEvent.IdTipoEventoNotificacion,
                Titulo = $"Nueva reunión: {reunion.TituloReunion}",
                Mensaje = $"Convocatoria para el {fechaReunionUtc:yyyy-MM-dd HH:mm} UTC ({reunion.Modalidad}).",
                Leida = false,
                FechaEnvio = utcNow
            });

            if (emailCanal is not null && !string.IsNullOrWhiteSpace(m.IdUsuarioNavigation.Correo))
            {
                var emailDisabled = await _db.PreferenciaNotificacion.AnyAsync(p =>
                    p.IdUsuario == m.IdUsuario &&
                    p.IdCanalNotificacion == emailCanal.IdCanalNotificacion &&
                    p.IdTipoEventoNotificacion == meetingEvent.IdTipoEventoNotificacion &&
                    !p.Habilitado, cancellationToken);

                if (!emailDisabled)
                {
                    await _email.SendAsync(
                        m.IdUsuarioNavigation.Correo,
                        "Nueva Reunión de Club Programada",
                        $"Reunión '{reunion.TituloReunion}' el {fechaReunionUtc:yyyy-MM-dd HH:mm} UTC ({reunion.EnlaceOLugar ?? reunion.Modalidad}).",
                        cancellationToken);
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        return new MeetingScheduleResult
        {
            Succeeded = true,
            StatusCode = StatusCodes.Status201Created,
            IdReunionClub = reunion.IdReunionClub,
            TotalInvitados = members.Count,
            Message = $"Reunión '{reunion.TituloReunion}' programada y notificada a {members.Count} miembro(s)."
        };
    }

    public async Task<ServiceResult> ConfirmAttendanceAsync(
        long userId,
        long idReunionClub,
        string estadoAsistencia,
        CancellationToken cancellationToken = default)
    {
        var reunion = await _db.ReunionClub.FirstOrDefaultAsync(r => r.IdReunionClub == idReunionClub, cancellationToken);
        if (reunion is null) return new ServiceResult(false, "Reunión no encontrada.");

        var member = await _db.MiembroClub
            .FirstOrDefaultAsync(m => m.IdClubLectura == reunion.IdClubLectura && m.IdUsuario == userId, cancellationToken);
        if (member is null) return new ServiceResult(false, "Debes ser miembro del club para confirmar asistencia.");

        var state = string.IsNullOrWhiteSpace(estadoAsistencia) ? "CONFIRMADA" : estadoAsistencia.Trim().ToUpperInvariant();
        if (!AllowedAttendances.Contains(state)) state = "CONFIRMADA";

        var existing = await _db.AsistenciaReunion
            .FirstOrDefaultAsync(a => a.IdReunionClub == idReunionClub && a.IdMiembroClub == member.IdMiembroClub, cancellationToken);
        if (existing is null)
        {
            _db.AsistenciaReunion.Add(new AsistenciaReunion
            {
                IdReunionClub = idReunionClub,
                IdMiembroClub = member.IdMiembroClub,
                EstadoAsistencia = state,
                FechaConfirmacion = _clock.UtcNow
            });
        }
        else
        {
            existing.EstadoAsistencia = state;
            existing.FechaConfirmacion = _clock.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Asistencia registrada como {state}.");
    }

    public async Task<ServiceResult> PostClubMessageAsync(
        long userId,
        long idClubLectura,
        string contenido,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contenido))
        {
            return new ServiceResult(false, "El mensaje no puede estar vacío.");
        }

        var isMember = await _db.MiembroClub.AnyAsync(m => m.IdClubLectura == idClubLectura && m.IdUsuario == userId, cancellationToken);
        if (!isMember) return new ServiceResult(false, "Debes unirte al club para publicar mensajes.");

        var msg = new MensajeClub
        {
            IdClubLectura = idClubLectura,
            IdUsuario = userId,
            ContenidoMensaje = contenido.Trim(),
            FechaPublicacion = _clock.UtcNow
        };
        _db.MensajeClub.Add(msg);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Mensaje publicado en el foro del club.", msg.IdMensajeClub);
    }

    public async Task<ServiceResult> ModerateClubMessageAsync(
        long actorUserId,
        bool canModerateAll,
        long idMensajeClub,
        CancellationToken cancellationToken = default)
    {
        var msg = await _db.MensajeClub.FirstOrDefaultAsync(m => m.IdMensajeClub == idMensajeClub, cancellationToken);
        if (msg is null) return new ServiceResult(false, "Mensaje no encontrado.");

        var isClubMod = await _db.MiembroClub.AnyAsync(m =>
            m.IdClubLectura == msg.IdClubLectura &&
            m.IdUsuario == actorUserId &&
            ModeratorRoles.Contains(m.IdRolClubNavigation.CodigoRolClub), cancellationToken);

        if (msg.IdUsuario != actorUserId && !isClubMod && !canModerateAll)
        {
            return new ServiceResult(false, "No autorizado para moderar este mensaje.");
        }

        _db.MensajeClub.Remove(msg); // baja lógica INACTIVO
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Mensaje desactivado (baja lógica INACTIVO).");
    }

    public async Task<ServiceResult> FollowUserAsync(long followerId, long followedId, CancellationToken cancellationToken = default)
    {
        if (followerId == followedId)
        {
            return new ServiceResult(false, "No puedes seguirte a ti mismo.");
        }

        var exists = await _db.SeguimientoUsuario.AnyAsync(s => s.IdUsuarioSeguidor == followerId && s.IdUsuarioSeguido == followedId, cancellationToken);
        if (exists) return new ServiceResult(true, "Ya sigues a este lector.");

        _db.SeguimientoUsuario.Add(new SeguimientoUsuario
        {
            IdUsuarioSeguidor = followerId,
            IdUsuarioSeguido = followedId,
            FechaSeguimiento = _clock.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Seguimiento registrado.");
    }

    public async Task<ServiceResult> CreateChallengeAsync(
        long userId,
        string nombreReto,
        int metaLibros,
        DateOnly fechaInicio,
        DateOnly fechaFin,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreReto) || metaLibros <= 0 || fechaFin < fechaInicio)
        {
            return new ServiceResult(false, "Datos inválidos para crear el reto de lectura.");
        }

        var reto = new RetoLectura
        {
            IdUsuario = userId,
            NombreReto = nombreReto.Trim(),
            MetaLibros = metaLibros,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin
        };
        _db.RetoLectura.Add(reto);
        await _db.SaveChangesAsync(cancellationToken);

        _db.ParticipanteReto.Add(new ParticipanteReto
        {
            IdRetoLectura = reto.IdRetoLectura,
            IdUsuario = userId,
            AvanceLibros = 0,
            Completado = false,
            FechaInscripcion = _clock.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Reto '{reto.NombreReto}' creado.", reto.IdRetoLectura);
    }

    public async Task<ServiceResult> JoinOrUpdateChallengeAsync(
        long userId,
        long idRetoLectura,
        int? nuevoAvance,
        CancellationToken cancellationToken = default)
    {
        var reto = await _db.RetoLectura.FirstOrDefaultAsync(r => r.IdRetoLectura == idRetoLectura, cancellationToken);
        if (reto is null) return new ServiceResult(false, "Reto no encontrado.");

        var part = await _db.ParticipanteReto
            .FirstOrDefaultAsync(p => p.IdRetoLectura == idRetoLectura && p.IdUsuario == userId, cancellationToken);
        if (part is null)
        {
            var initial = Math.Max(0, nuevoAvance ?? 0);
            part = new ParticipanteReto
            {
                IdRetoLectura = idRetoLectura,
                IdUsuario = userId,
                AvanceLibros = initial,
                Completado = initial >= reto.MetaLibros,
                FechaInscripcion = _clock.UtcNow
            };
            _db.ParticipanteReto.Add(part);
        }
        else if (nuevoAvance.HasValue)
        {
            part.AvanceLibros = Math.Max(0, nuevoAvance.Value);
            part.Completado = part.AvanceLibros >= reto.MetaLibros;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Avance en '{reto.NombreReto}': {part.AvanceLibros}/{reto.MetaLibros}.");
    }

    public async Task<ServiceResult> RecommendBookAsync(
        long senderId,
        long receiverId,
        long idLibro,
        string? mensaje,
        CancellationToken cancellationToken = default)
    {
        if (senderId == receiverId)
        {
            return new ServiceResult(false, "Selecciona otro lector para enviar la recomendación.");
        }

        var book = await _db.Libro.FirstOrDefaultAsync(l => l.IdLibro == idLibro, cancellationToken);
        if (book is null) return new ServiceResult(false, "Libro no encontrado.");

        var utcNow = _clock.UtcNow;
        var rec = new RecomendacionLibro
        {
            IdUsuarioEmisor = senderId,
            IdUsuarioReceptor = receiverId,
            IdLibro = idLibro,
            MensajeRecomendacion = string.IsNullOrWhiteSpace(mensaje) ? null : mensaje.Trim(),
            Vista = false,
            FechaRecomendacion = utcNow
        };
        _db.RecomendacionLibro.Add(rec);

        var canal = await _db.CanalNotificacion.FirstOrDefaultAsync(c => c.CodigoCanal == "APP", cancellationToken)
                    ?? await _db.CanalNotificacion.OrderBy(c => c.IdCanalNotificacion).FirstAsync(cancellationToken);
        var evt = await _db.TipoEventoNotificacion.FirstOrDefaultAsync(e => e.CodigoEvento == "RECOMENDACION", cancellationToken)
                  ?? await _db.TipoEventoNotificacion.OrderBy(e => e.IdTipoEventoNotificacion).FirstAsync(cancellationToken);

        _db.Notificacion.Add(new Notificacion
        {
            IdUsuario = receiverId,
            IdCanalNotificacion = canal.IdCanalNotificacion,
            IdTipoEventoNotificacion = evt.IdTipoEventoNotificacion,
            Titulo = $"Libro recomendado: {book.TituloOriginal}",
            Mensaje = string.IsNullOrWhiteSpace(mensaje) ? "Un lector te recomendó este libro." : mensaje.Trim(),
            Leida = false,
            FechaEnvio = utcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Recomendación de '{book.TituloOriginal}' enviada.", rec.IdRecomendacionLibro);
    }

    public async Task<ServiceResult> MarkRecommendationSeenAsync(long receiverId, long idRecomendacionLibro, CancellationToken cancellationToken = default)
    {
        var rec = await _db.RecomendacionLibro
            .FirstOrDefaultAsync(r => r.IdRecomendacionLibro == idRecomendacionLibro && r.IdUsuarioReceptor == receiverId, cancellationToken);
        if (rec is null) return new ServiceResult(false, "Recomendación no encontrada.");

        rec.Vista = true;
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Recomendación marcada como vista.");
    }
}
