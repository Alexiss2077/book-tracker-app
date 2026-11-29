using System.ComponentModel.DataAnnotations;
using BookTracker.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookTracker.Web.Models.Reading;

public sealed class PauseIntervalInput
{
    public DateTime HoraInicio { get; set; }
    public DateTime? HoraFin { get; set; }
    public int SegundosPausa { get; set; }
    public string? Motivo { get; set; }
}

public sealed class CompleteReadingSessionViewModel
{
    [Required]
    [Display(Name = "Ejemplar de lectura")]
    public long IdEjemplarUsuario { get; set; }

    [Display(Name = "Lugar de lectura")]
    public long? IdLugarLectura { get; set; }

    [StringLength(255)]
    [Display(Name = "O nuevo lugar de lectura")]
    public string? NuevoLugarNombre { get; set; }

    [Required]
    public DateTime FechaInicio { get; set; }

    [Required]
    public DateTime FechaFin { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Página inicial")]
    public int PaginaInicio { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Página final")]
    public int PaginaFin { get; set; }

    /// <summary>
    /// JSON opcional de pausas [{horaInicio, horaFin, segundosPausa, motivo}].
    /// </summary>
    public string? PausasJson { get; set; }

    [StringLength(255)]
    [Display(Name = "Notas de la sesión (opcional)")]
    public string? Descripcion { get; set; }
}

public sealed class SessionCompletionResult
{
    public bool Succeeded { get; set; }
    public string Message { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public long? IdSesionLectura { get; set; }
    public int MinutosNetos { get; set; }
    public decimal PaginasPorMinuto { get; set; }
    public decimal PorcentajeAvance { get; set; }
    public int RachaActualDias { get; set; }
    public bool LibroCompletado { get; set; }
    public bool LogroDesbloqueado { get; set; }
}

public sealed class CreateNoteViewModel
{
    [Required]
    public long IdCicloLectura { get; set; }

    [Required]
    [Display(Name = "Tipo de nota")]
    public long IdTipoNota { get; set; }

    [Required(ErrorMessage = "El título de la nota es obligatorio.")]
    [StringLength(255)]
    [Display(Name = "Título")]
    public string TituloNota { get; set; } = string.Empty;

    [Required(ErrorMessage = "El contenido de la nota es obligatorio.")]
    [Display(Name = "Contenido")]
    public string Contenido { get; set; } = string.Empty;

    [Range(1, 100000)]
    [Display(Name = "Página")]
    public int? NumeroPagina { get; set; }

    [StringLength(80)]
    [Display(Name = "Capítulo")]
    public string? Capitulo { get; set; }

    [Display(Name = "Nota privada (solo visible para ti)")]
    public bool EsPrivada { get; set; } = true;

    [Display(Name = "Etiqueta (opcional)")]
    public long? IdEtiqueta { get; set; }

    [Display(Name = "Imagen adjunta (JPG/PNG máx. 5 MB)")]
    public IFormFile? Adjunto { get; set; }
}

public sealed class CreateCitaViewModel
{
    [Required]
    public long IdCicloLectura { get; set; }

    [Required(ErrorMessage = "El texto de la cita es obligatorio.")]
    [Display(Name = "Cita textual")]
    public string TextoCita { get; set; } = string.Empty;

    [Range(1, 100000)]
    [Display(Name = "Página")]
    public int? NumeroPagina { get; set; }

    [StringLength(255)]
    [Display(Name = "Comentario personal")]
    public string? ComentarioPersonal { get; set; }

    [Display(Name = "Marcar como favorita")]
    public bool EsFavorita { get; set; }
}

public sealed class ReadingSessionRowViewModel
{
    public long IdSesionLectura { get; set; }
    public string TituloLibro { get; set; } = string.Empty;
    public int NumeroLectura { get; set; }
    public string? Lugar { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public DateTime FechaInicioLocal { get; set; }
    public DateTime? FechaFinLocal { get; set; }
    public int PaginaInicio { get; set; }
    public int PaginaFin { get; set; }
    public int MinutosNetos { get; set; }
    public decimal PaginasPorMinuto { get; set; }
    public int CantidadPausas { get; set; }
}

public sealed class ReadingNoteCardViewModel
{
    public long IdNota { get; set; }
    public string TituloLibro { get; set; } = string.Empty;
    public string TipoNota { get; set; } = string.Empty;
    public string TituloNota { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty;
    public int? NumeroPagina { get; set; }
    public string? Capitulo { get; set; }
    public bool EsPrivada { get; set; }
    public string AutorNombre { get; set; } = string.Empty;
    public bool EsPropia { get; set; }
    public DateTime FechaCreacion { get; set; }
    public IReadOnlyList<string> Etiquetas { get; set; } = [];
    public long? IdAdjunto { get; set; }
    public string? AdjuntoNombre { get; set; }
}

public sealed class ReadingCitaCardViewModel
{
    public long IdCita { get; set; }
    public string TituloLibro { get; set; } = string.Empty;
    public string TextoCita { get; set; } = string.Empty;
    public int? NumeroPagina { get; set; }
    public string? ComentarioPersonal { get; set; }
    public bool EsFavorita { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public sealed class ReadingCycleSummaryViewModel
{
    public long IdCicloLectura { get; set; }
    public long IdEjemplarUsuario { get; set; }
    public string TituloLibro { get; set; } = string.Empty;
    public int NumeroLectura { get; set; }
    public string EstadoCiclo { get; set; } = string.Empty;
    public int PaginaActual { get; set; }
    public int TotalPaginas { get; set; }
    public decimal PorcentajeAvance { get; set; }
    public string? UrlPortada { get; set; }
}

public sealed class ReadingDashboardViewModel
{
    public string? Q { get; set; }
    public long? SelectedEjemplarId { get; set; }
    public ReadingCycleSummaryViewModel? ActiveCycle { get; set; }

    public IReadOnlyList<ReadingCycleSummaryViewModel> Cycles { get; set; } = [];
    public IReadOnlyList<SelectListItem> Ejemplares { get; set; } = [];
    public IReadOnlyList<SelectListItem> LugaresLectura { get; set; } = [];
    public IReadOnlyList<SelectListItem> TiposNota { get; set; } = [];
    public IReadOnlyList<SelectListItem> Etiquetas { get; set; } = [];
    public IReadOnlyList<ReadingSessionRowViewModel> Sessions { get; set; } = [];
    public IReadOnlyList<ReadingNoteCardViewModel> Notes { get; set; } = [];
    public IReadOnlyList<ReadingCitaCardViewModel> Citas { get; set; } = [];

    public int RachaActualDias { get; set; }
    public DateTime DefaultInicioLocal { get; set; }
    public DateTime DefaultFinLocal { get; set; }
}

public sealed class CriterionScoreInput
{
    public long IdCriterioCalificacion { get; set; }
    public string NombreCriterio { get; set; } = string.Empty;

    [Range(1.0, 5.0)]
    public decimal? Puntaje { get; set; }
}

public sealed class SubmitReviewViewModel
{
    [Required]
    [Display(Name = "Ciclo de lectura")]
    public long IdCicloLectura { get; set; }

    [Required(ErrorMessage = "El título de la reseña es obligatorio.")]
    [StringLength(255)]
    [Display(Name = "Título de la reseña")]
    public string TituloResena { get; set; } = string.Empty;

    [Required(ErrorMessage = "El contenido de la reseña es obligatorio.")]
    [Display(Name = "Reseña")]
    public string ContenidoResena { get; set; } = string.Empty;

    [Range(1.0, 5.0, ErrorMessage = "La calificación debe estar entre 1.0 y 5.0.")]
    [Display(Name = "Calificación global (1.0 - 5.0)")]
    public decimal PuntajeGlobal { get; set; } = 5.0m;

    [Display(Name = "Contiene spoilers")]
    public bool ContieneSpoilers { get; set; }

    [Required]
    [Display(Name = "Visibilidad")]
    public string Visibilidad { get; set; } = "PUBLICO";

    public List<CriterionScoreInput> Criterios { get; set; } = [];
}

public sealed class ReviewCommentItemViewModel
{
    public long IdResenaComentario { get; set; }
    public long IdUsuario { get; set; }
    public string Autor { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty;
    public DateTime FechaComentario { get; set; }
    public bool PuedeDesactivar { get; set; }
}

public sealed class ReviewCardViewModel
{
    public long IdResena { get; set; }
    public long IdLibro { get; set; }
    public string TituloLibro { get; set; } = string.Empty;
    public long AutorId { get; set; }
    public string AutorNombre { get; set; } = string.Empty;
    public string TituloResena { get; set; } = string.Empty;
    public string ContenidoResena { get; set; } = string.Empty;
    public bool ContieneSpoilers { get; set; }
    public string Visibilidad { get; set; } = string.Empty;
    public DateTime FechaPublicacion { get; set; }
    public decimal? PuntajeGlobal { get; set; }
    public IReadOnlyList<(string Criterio, decimal Puntaje)> Criterios { get; set; } = [];
    public int TotalMeGusta { get; set; }
    public int TotalUtil { get; set; }
    public int TotalInspiradora { get; set; }
    public string? ReaccionUsuario { get; set; }
    public bool PuedeModerar { get; set; }
    public IReadOnlyList<ReviewCommentItemViewModel> Comentarios { get; set; } = [];
}

public sealed class BookRatingAverageViewModel
{
    public long IdLibro { get; set; }
    public string TituloLibro { get; set; } = string.Empty;
    public string Generos { get; set; } = string.Empty;
    public decimal PromedioGlobal { get; set; }
    public int TotalCalificaciones { get; set; }
}

public sealed class GenreRatingAverageViewModel
{
    public string Genero { get; set; } = string.Empty;
    public decimal PromedioGenero { get; set; }
    public int TotalCalificaciones { get; set; }
}

public sealed class ReviewsPortalViewModel
{
    public long? IdLibroFilter { get; set; }
    public bool SoloConSpoilersOcultos { get; set; } = true;

    public SubmitReviewViewModel NewReview { get; set; } = new();
    public IReadOnlyList<SelectListItem> UserCycles { get; set; } = [];
    public IReadOnlyList<SelectListItem> Libros { get; set; } = [];
    public IReadOnlyList<ReviewCardViewModel> Reviews { get; set; } = [];
    public IReadOnlyList<BookRatingAverageViewModel> BookAverages { get; set; } = [];
    public IReadOnlyList<GenreRatingAverageViewModel> GenreAverages { get; set; } = [];
}

public sealed class CreateMetaViewModel
{
    [Required]
    [Display(Name = "Tipo de meta")]
    public long IdTipoMeta { get; set; }

    [Required(ErrorMessage = "El título de la meta es obligatorio.")]
    [StringLength(255)]
    [Display(Name = "Título de la meta")]
    public string TituloMeta { get; set; } = string.Empty;

    [Range(1, 1000000, ErrorMessage = "El objetivo debe ser mayor a cero.")]
    [Display(Name = "Valor objetivo")]
    public int ValorObjetivo { get; set; } = 12;

    [Required]
    [Display(Name = "Fecha inicio")]
    public DateOnly FechaInicio { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [Required]
    [Display(Name = "Fecha fin")]
    public DateOnly FechaFin { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));
}

public sealed class CreateHabitoViewModel
{
    [Required(ErrorMessage = "El nombre del hábito es obligatorio.")]
    [StringLength(255)]
    [Display(Name = "Nombre del hábito")]
    public string NombreHabito { get; set; } = string.Empty;

    [Range(1, 1440, ErrorMessage = "Los minutos diarios deben ser mayores a cero.")]
    [Display(Name = "Minutos objetivo diario")]
    public int MinutosObjetivoDiario { get; set; } = 20;

    [Range(1, 7)]
    [Display(Name = "Día de la semana (1=Lun ... 7=Dom)")]
    public int DiaSemana { get; set; } = 1;

    [Required]
    [Display(Name = "Hora programada")]
    public TimeOnly HoraProgramada { get; set; } = new(20, 0);
}

public sealed class MetaGoalCardViewModel
{
    public long IdMetaLectura { get; set; }
    public string TituloMeta { get; set; } = string.Empty;
    public string TipoMeta { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
    public int ValorObjetivo { get; set; }
    public int ValorAcumulado { get; set; }
    public decimal PorcentajeCumplimiento { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public string EstadoMeta { get; set; } = string.Empty;
}

public sealed class HabitCardViewModel
{
    public long IdHabitoLectura { get; set; }
    public string NombreHabito { get; set; } = string.Empty;
    public int MinutosObjetivoDiario { get; set; }
    public DateOnly FechaInicio { get; set; }
    public bool ActivoHabito { get; set; }
    public int DiasConsecutivosActual { get; set; }
    public int MejorRachaDias { get; set; }
    public int MinutosHoy { get; set; }
    public bool CumplidoHoy { get; set; }
    public IReadOnlyList<string> Horarios { get; set; } = [];
}

public sealed class HabitsGoalsDashboardViewModel
{
    public IReadOnlyList<MetaGoalCardViewModel> Metas { get; set; } = [];
    public IReadOnlyList<HabitCardViewModel> Habitos { get; set; } = [];
    public IReadOnlyList<SelectListItem> TiposMeta { get; set; } = [];
    public CreateMetaViewModel NewMeta { get; set; } = new();
    public CreateHabitoViewModel NewHabito { get; set; } = new();
}
