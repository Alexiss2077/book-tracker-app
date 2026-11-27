using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookTracker.Web.Models.Community;

// ===================== B5 y B6: Recordatorios, Notificaciones, Logros, Niveles y Puntos =====================

public sealed class ReminderCardViewModel
{
    public long IdRecordatorio { get; set; }
    public string ObjetivoNombre { get; set; } = string.Empty;
    public string Canal { get; set; } = string.Empty;
    public TimeOnly Hora { get; set; }
    public string Frecuencia { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class NotificationPreferenceRowViewModel
{
    public long IdCanalNotificacion { get; set; }
    public string CanalNombre { get; set; } = string.Empty;
    public long IdTipoEventoNotificacion { get; set; }
    public string EventoNombre { get; set; } = string.Empty;
    public bool Habilitado { get; set; }
}

public sealed class NotificationItemViewModel
{
    public long IdNotificacion { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string Canal { get; set; } = string.Empty;
    public string Evento { get; set; } = string.Empty;
    public bool Leida { get; set; }
    public DateTime FechaEnvio { get; set; }
    public DateTime? FechaLectura { get; set; }
}

public sealed class AchievementCardViewModel
{
    public long IdLogro { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Criterio { get; set; } = string.Empty;
    public int Puntos { get; set; }
    public bool Obtenido { get; set; }
    public DateTime? FechaObtencion { get; set; }
}

public sealed class PointsMovementRowViewModel
{
    public long IdMovimientoPuntos { get; set; }
    public string TipoMovimiento { get; set; } = string.Empty;
    public int CantidadPuntos { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public DateTime FechaMovimiento { get; set; }
}

public sealed class NotificationsGamificationDashboardViewModel
{
    public int TotalPuntos { get; set; }
    public string NivelActualNombre { get; set; } = string.Empty;
    public int NivelActualNumero { get; set; }
    public int NivelPuntosMin { get; set; }
    public int NivelPuntosMax { get; set; }
    public int ProgresoNivelPorcentaje { get; set; }
    public int NoLeidasCount { get; set; }

    public IReadOnlyList<ReminderCardViewModel> Recordatorios { get; set; } = [];
    public IReadOnlyList<NotificationPreferenceRowViewModel> Preferencias { get; set; } = [];
    public IReadOnlyList<NotificationItemViewModel> Notificaciones { get; set; } = [];
    public IReadOnlyList<AchievementCardViewModel> Logros { get; set; } = [];
    public IReadOnlyList<PointsMovementRowViewModel> MovimientosPuntos { get; set; } = [];

    public IReadOnlyList<SelectListItem> Habitos { get; set; } = [];
    public IReadOnlyList<SelectListItem> Metas { get; set; } = [];
    public IReadOnlyList<SelectListItem> Canales { get; set; } = [];
    public IReadOnlyList<SelectListItem> TiposEvento { get; set; } = [];
}

// ===================== B7 y B9: Estadísticas, Reportes, Sync, Exportación y 10 Consultas AR =====================

public sealed record Q1ActiveUserDto(long IdUsuario, string NombreUsuario, string NombreCompleto, string Pais, string CodigoRol, int NivelJerarquia, string AlgoritmoHash, int CostoHash, bool RequiereCambio);
public sealed record Q2PopularBookDto(long IdLibro, string TituloOriginal, string AutorPrincipal, string NombreEditorial, string NombreFormato, int TotalLectoresUnicos, int TotalEjemplares);
public sealed record Q3UserInvestmentDto(long IdUsuario, string NombreUsuario, string Moneda, int TotalCopiasFisicas, int TotalArchivosDigitales, decimal InversionTotal);
public sealed record Q4PendingPrivacyConsentDto(long IdUsuario, string NombreUsuario, string Correo);
public sealed record Q5ReadingSpeedAboveGlobalDto(long IdUsuario, string NombreUsuario, string NombreGenero, int MinutosTotales, decimal PromedioPpm);
public sealed record Q6TopRatedBooksDto(long IdLibro, string TituloOriginal, decimal PuntajeGlobalPromedio, decimal? PromedioCriterios, int ResenasSinSpoilers, int TotalReacciones);
public sealed record Q7ActiveStreakGamifiedDto(long IdUsuario, string NombreUsuario, string NombreNivel, int DiasRachaActual, int TotalLogrosDesbloqueados, int PuntosAcumulados);
public sealed record Q8ClubActivityDto(long IdClubLectura, string NombreClub, string Privacidad, int TotalMiembros, int TotalLibrosAsignados, int TotalReuniones);
public sealed record Q9AuditSecurityTimelineDto(string OrigenEvento, string TipoEvento, string SujetoOCorreo, string IpOrigen, string Detalle, DateTime FechaUtc);
public sealed record Q10MultiFormatCompletedReaderDto(long IdUsuario, string NombreUsuario, string Correo);

public sealed class RelationalAlgebraReportViewModel
{
    public IReadOnlyList<Q1ActiveUserDto> Q1 { get; set; } = [];
    public IReadOnlyList<Q2PopularBookDto> Q2 { get; set; } = [];
    public IReadOnlyList<Q3UserInvestmentDto> Q3 { get; set; } = [];
    public IReadOnlyList<Q4PendingPrivacyConsentDto> Q4 { get; set; } = [];
    public IReadOnlyList<Q5ReadingSpeedAboveGlobalDto> Q5 { get; set; } = [];
    public IReadOnlyList<Q6TopRatedBooksDto> Q6 { get; set; } = [];
    public IReadOnlyList<Q7ActiveStreakGamifiedDto> Q7 { get; set; } = [];
    public IReadOnlyList<Q8ClubActivityDto> Q8 { get; set; } = [];
    public IReadOnlyList<Q9AuditSecurityTimelineDto> Q9 { get; set; } = [];
    public IReadOnlyList<Q10MultiFormatCompletedReaderDto> Q10 { get; set; } = [];
}

public sealed class DailyStatRowViewModel
{
    public DateOnly Fecha { get; set; }
    public int MinutosLeidos { get; set; }
    public int PaginasLeidas { get; set; }
    public int SesionesCompletadas { get; set; }
}

public sealed class MonthlyStatRowViewModel
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string Nivel { get; set; } = string.Empty;
    public int TotalMinutos { get; set; }
    public int TotalPaginas { get; set; }
    public int LibrosTerminados { get; set; }
}

public sealed class GeneratedReportRowViewModel
{
    public long IdReporteGenerado { get; set; }
    public string TipoReporte { get; set; } = string.Empty;
    public string FormatoExportacion { get; set; } = string.Empty;
    public DateTime FechaGeneracion { get; set; }
    public string? Descripcion { get; set; }
}

public sealed class SyncDeviceRowViewModel
{
    public long IdDispositivoUsuario { get; set; }
    public string NombreDispositivo { get; set; } = string.Empty;
    public string SistemaOperativo { get; set; } = string.Empty;
    public DateTime? UltimaSincronizacion { get; set; }
    public int UltimosRegistros { get; set; }
    public string? UltimoResultado { get; set; }
}

public sealed class DataExportRowViewModel
{
    public long IdExportacionDatos { get; set; }
    public string FormatoArchivo { get; set; } = string.Empty;
    public string EstadoExportacion { get; set; } = string.Empty;
    public string HashSha256 { get; set; } = string.Empty;
    public DateTime FechaSolicitud { get; set; }
}

public sealed class StatsAndSyncDashboardViewModel
{
    public bool CanViewGlobalQueries { get; set; }
    public int TotalMinutos { get; set; }
    public int TotalPaginas { get; set; }
    public int TotalSesiones { get; set; }
    public IReadOnlyList<DailyStatRowViewModel> EstadisticasDiarias { get; set; } = [];
    public IReadOnlyList<MonthlyStatRowViewModel> EstadisticasMensuales { get; set; } = [];
    public IReadOnlyList<GeneratedReportRowViewModel> ReportesGenerados { get; set; } = [];
    public IReadOnlyList<SyncDeviceRowViewModel> Dispositivos { get; set; } = [];
    public IReadOnlyList<DataExportRowViewModel> Exportaciones { get; set; } = [];
    public RelationalAlgebraReportViewModel ConsultasAR { get; set; } = new();
}

// ===================== B8 y S05: Clubes, Reuniones, Asistencia, Mensajes, Retos y Recomendaciones =====================

public sealed class ClubMeetingCardViewModel
{
    public long IdReunionClub { get; set; }
    public string TituloReunion { get; set; } = string.Empty;
    public DateTime FechaReunion { get; set; }
    public string Modalidad { get; set; } = string.Empty;
    public string? EnlaceOLugar { get; set; }
    public int TotalConfirmados { get; set; }
    public string? MiAsistencia { get; set; }
}

public sealed class ClubMessageRowViewModel
{
    public long IdMensajeClub { get; set; }
    public string Autor { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty;
    public DateTime FechaPublicacion { get; set; }
    public bool PuedeModerar { get; set; }
}

public sealed class ClubCardViewModel
{
    public long IdClubLectura { get; set; }
    public string NombreClub { get; set; } = string.Empty;
    public string Privacidad { get; set; } = string.Empty;
    public int LimiteMiembros { get; set; }
    public int TotalMiembros { get; set; }
    public bool EsMiembro { get; set; }
    public string? MiRolCodigo { get; set; }
    public bool PuedeConvocarReuniones { get; set; }
    public string? LibroActual { get; set; }
    public long? LibroClubActualId { get; set; }
    public IReadOnlyList<ClubMeetingCardViewModel> Reuniones { get; set; } = [];
    public IReadOnlyList<ClubMessageRowViewModel> Mensajes { get; set; } = [];
}

public sealed class ScheduleMeetingRequest
{
    [Required]
    public long IdClubLectura { get; set; }
    public long? IdLibroClub { get; set; }
    [Required]
    [StringLength(255)]
    public string TituloReunion { get; set; } = string.Empty;
    [Required]
    public DateTime FechaReunion { get; set; }
    [Required]
    [StringLength(30)]
    public string Modalidad { get; set; } = "VIRTUAL";
    [StringLength(500)]
    public string? EnlaceOLugar { get; set; }
    [StringLength(255)]
    public string? Descripcion { get; set; }
}

public sealed class MeetingScheduleResult
{
    public bool Succeeded { get; set; }
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public long? IdReunionClub { get; set; }
    public int TotalInvitados { get; set; }
}

public sealed class ReadingChallengeCardViewModel
{
    public long IdRetoLectura { get; set; }
    public string NombreReto { get; set; } = string.Empty;
    public int MetaLibros { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public bool Participando { get; set; }
    public int AvanceLibros { get; set; }
    public bool Completado { get; set; }
    public int TotalParticipantes { get; set; }
}

public sealed class BookRecommendationRowViewModel
{
    public long IdRecomendacionLibro { get; set; }
    public string Emisor { get; set; } = string.Empty;
    public string Receptor { get; set; } = string.Empty;
    public string TituloLibro { get; set; } = string.Empty;
    public string? Mensaje { get; set; }
    public bool Vista { get; set; }
    public bool EsRecibida { get; set; }
    public DateTime FechaRecomendacion { get; set; }
}

public sealed class ClubsCommunityDashboardViewModel
{
    public IReadOnlyList<ClubCardViewModel> Clubes { get; set; } = [];
    public IReadOnlyList<ReadingChallengeCardViewModel> Retos { get; set; } = [];
    public IReadOnlyList<BookRecommendationRowViewModel> Recomendaciones { get; set; } = [];
    public IReadOnlyList<string> Siguiendo { get; set; } = [];
    public IReadOnlyList<SelectListItem> Libros { get; set; } = [];
    public IReadOnlyList<SelectListItem> OtrosUsuarios { get; set; } = [];
}
