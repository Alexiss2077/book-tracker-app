using System.ComponentModel.DataAnnotations;
using BookTracker.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookTracker.Web.Models.Catalog;

public sealed class CatalogEditionSummary
{
    public long IdEdicion { get; set; }
    public string Isbn13 { get; set; } = string.Empty;
    public string? Isbn10 { get; set; }
    public int AnioEdicion { get; set; }
    public int NumeroPaginas { get; set; }
    public string Editorial { get; set; } = string.Empty;
    public string Formato { get; set; } = string.Empty;
    public string Idioma { get; set; } = string.Empty;
    public string? UrlPortada { get; set; }
}

public sealed class CatalogBookCardViewModel
{
    public long IdLibro { get; set; }
    public string TituloOriginal { get; set; } = string.Empty;
    public int? AnioPublicacionOriginal { get; set; }
    public string? Sinopsis { get; set; }
    public IReadOnlyList<string> Autores { get; set; } = [];
    public IReadOnlyList<string> Generos { get; set; } = [];
    public string? SerieInfo { get; set; }
    public IReadOnlyList<CatalogEditionSummary> Ediciones { get; set; } = [];
}

public sealed class CatalogSearchViewModel
{
    public string? Q { get; set; }
    public long? IdGenero { get; set; }
    public long? IdEditorial { get; set; }
    public long? IdFormatoLibro { get; set; }
    public int? AnioDesde { get; set; }
    public int? AnioHasta { get; set; }
    public IReadOnlyList<CatalogBookCardViewModel> Books { get; set; } = [];
    public IReadOnlyList<SelectListItem> Generos { get; set; } = [];
    public IReadOnlyList<SelectListItem> Editoriales { get; set; } = [];
    public IReadOnlyList<SelectListItem> Formatos { get; set; } = [];
}

public sealed class CatalogRegisterBookViewModel
{
    [Required(ErrorMessage = "El título original de la obra es obligatorio.")]
    [StringLength(255)]
    [Display(Name = "Título original")]
    public string TituloOriginal { get; set; } = string.Empty;

    [Range(1450, 2100, ErrorMessage = "El año original debe estar entre 1450 y 2100.")]
    [Display(Name = "Año de publicación original")]
    public int? AnioPublicacionOriginal { get; set; }

    [Display(Name = "Sinopsis")]
    public string? Sinopsis { get; set; }

    [Required(ErrorMessage = "Selecciona un autor.")]
    [Display(Name = "Autor")]
    public long IdAutor { get; set; }

    [Required]
    [Display(Name = "Tipo de colaboración")]
    public long IdTipoColaborador { get; set; }

    [Required(ErrorMessage = "Selecciona un género literario.")]
    [Display(Name = "Género")]
    public long IdGenero { get; set; }

    [Display(Name = "Serie / Saga (opcional)")]
    public long? IdSerieLibro { get; set; }

    [Range(0.01, 9999)]
    [Display(Name = "Número de volumen")]
    public decimal? NumeroVolumen { get; set; }

    [Required(ErrorMessage = "Selecciona una editorial.")]
    [Display(Name = "Editorial")]
    public long IdEditorial { get; set; }

    [Required]
    [Display(Name = "Idioma")]
    public long IdIdioma { get; set; }

    [Required]
    [Display(Name = "Formato del libro")]
    public long IdFormatoLibro { get; set; }

    [Required(ErrorMessage = "El ISBN-13 es obligatorio.")]
    [StringLength(20)]
    [Display(Name = "ISBN-13 (validación Módulo 10)")]
    public string Isbn13 { get; set; } = string.Empty;

    [StringLength(15)]
    [Display(Name = "ISBN-10 (opcional, validación Módulo 11)")]
    public string? Isbn10 { get; set; }

    [Required]
    [Range(1450, 2100, ErrorMessage = "El año de edición debe estar entre 1450 y 2100.")]
    [Display(Name = "Año de edición")]
    public int AnioEdicion { get; set; } = 2026;

    [Required]
    [Range(1, 50000, ErrorMessage = "El número de páginas debe ser mayor a cero.")]
    [Display(Name = "Número de páginas")]
    public int NumeroPaginas { get; set; } = 250;

    [StringLength(500)]
    [Display(Name = "URL de portada (opcional)")]
    public string? UrlPortada { get; set; }

    public IReadOnlyList<SelectListItem> Autores { get; set; } = [];
    public IReadOnlyList<SelectListItem> TiposColaborador { get; set; } = [];
    public IReadOnlyList<SelectListItem> Generos { get; set; } = [];
    public IReadOnlyList<SelectListItem> Series { get; set; } = [];
    public IReadOnlyList<SelectListItem> Editoriales { get; set; } = [];
    public IReadOnlyList<SelectListItem> Idiomas { get; set; } = [];
    public IReadOnlyList<SelectListItem> Formatos { get; set; } = [];
    public long? ConflictingBookId { get; set; }
}

public sealed class BookDetailsViewModel
{
    public CatalogBookCardViewModel Book { get; set; } = null!;
    public IReadOnlyList<SelectListItem> EstadosLectura { get; set; } = [];
}

public sealed class LibraryItemViewModel
{
    public long IdEjemplarUsuario { get; set; }
    public long IdLibro { get; set; }
    public long IdEdicion { get; set; }
    public string TituloLibro { get; set; } = string.Empty;
    public string Autores { get; set; } = string.Empty;
    public string Isbn13 { get; set; } = string.Empty;
    public string? UrlPortada { get; set; }
    public string Formato { get; set; } = string.Empty;
    public string Editorial { get; set; } = string.Empty;
    public long IdEstadoLectura { get; set; }
    public string EstadoCodigo { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public bool EsFavorito { get; set; }
    public DateOnly FechaAlta { get; set; }
    public IReadOnlyList<string> Estantes { get; set; } = [];
    public IReadOnlyList<string> Colecciones { get; set; } = [];
    public IReadOnlyList<string> Etiquetas { get; set; } = [];
    public string? CopiaFisicaResumen { get; set; }
    public long? IdArchivoDigital { get; set; }
    public string? ArchivoDigitalResumen { get; set; }
    public string? ArchivoHashSha256 { get; set; }
    public string? AdquisicionResumen { get; set; }
}

public sealed class LibraryDashboardViewModel
{
    public string? Q { get; set; }
    public long? IdEstadoLectura { get; set; }
    public long? IdEstante { get; set; }
    public long? IdColeccion { get; set; }
    public long? IdEtiqueta { get; set; }
    public bool SoloFavoritos { get; set; }

    public IReadOnlyList<LibraryItemViewModel> Items { get; set; } = [];
    public IReadOnlyList<Estante> Estantes { get; set; } = [];
    public IReadOnlyList<Coleccion> Colecciones { get; set; } = [];
    public IReadOnlyList<Etiqueta> Etiquetas { get; set; } = [];
    public IReadOnlyList<WishlistItem> Wishlist { get; set; } = [];
    public IReadOnlyList<SelectListItem> EstadosLectura { get; set; } = [];
    public IReadOnlyList<SelectListItem> AvailableEditions { get; set; } = [];
    public IReadOnlyList<SelectListItem> AvailableBooks { get; set; } = [];
}

public sealed class AcquireEditionViewModel
{
    [Required]
    [Display(Name = "Edición del catálogo")]
    public long IdEdicion { get; set; }

    [Required]
    [Display(Name = "Fuente de adquisición")]
    public long IdFuenteAdquisicion { get; set; }

    [Required]
    [Display(Name = "Estado de lectura inicial")]
    public long IdEstadoLectura { get; set; }

    [Required]
    [Display(Name = "Modalidad de ejemplar")]
    public string Modalidad { get; set; } = "FISICO";

    [Required]
    [StringLength(50)]
    [Display(Name = "Tipo de adquisición")]
    public string TipoAdquisicion { get; set; } = "COMPRA";

    [Required]
    [Display(Name = "Fecha de adquisición")]
    public DateOnly FechaAdquisicion { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [Range(0, 999999)]
    [Display(Name = "Precio pagado")]
    public decimal? PrecioPagado { get; set; } = 0m;

    [Required]
    [StringLength(3, MinimumLength = 3)]
    [Display(Name = "Moneda (ISO 3 letras)")]
    public string Moneda { get; set; } = "MXN";

    // Copia física + ubicación
    [StringLength(50)]
    [Display(Name = "Estado de conservación")]
    public string EstadoConservacion { get; set; } = "NUEVO";

    [Display(Name = "Ejemplar firmado")]
    public bool EstaFirmado { get; set; }

    [StringLength(50)]
    [Display(Name = "Código de inventario personal")]
    public string? CodigoInventario { get; set; }

    [Display(Name = "Ubicación física existente")]
    public long? IdUbicacionFisica { get; set; }

    [StringLength(255)]
    [Display(Name = "O nueva ubicación física (ej. Estantería Sala)")]
    public string? NuevaUbicacionNombre { get; set; }

    [StringLength(255)]
    [Display(Name = "Referencia de espacio (balda / habitación)")]
    public string? ReferenciaEspacio { get; set; }

    // Archivo digital (<= 100 MB, SHA-256)
    [StringLength(30)]
    [Display(Name = "Formato digital")]
    public string FormatoArchivo { get; set; } = "EPUB";

    [Display(Name = "Archivo digital (EPUB / PDF, máx. 100 MB)")]
    public IFormFile? ArchivoDigital { get; set; }

    // Suscripción digital
    [Display(Name = "Suscripción existente (opcional)")]
    public long? IdSuscripcionLectura { get; set; }

    [StringLength(255)]
    [Display(Name = "O nuevo plan de suscripción (ej. Kindle Unlimited)")]
    public string? NuevoPlanSuscripcion { get; set; }

    public IReadOnlyList<SelectListItem> Ediciones { get; set; } = [];
    public IReadOnlyList<SelectListItem> Fuentes { get; set; } = [];
    public IReadOnlyList<FuenteAdquisicionGrupo> FuentesAgrupadas { get; set; } = [];
    public IReadOnlyList<SelectListItem> Estados { get; set; } = [];
    public IReadOnlyList<SelectListItem> Ubicaciones { get; set; } = [];
    public IReadOnlyList<SelectListItem> Suscripciones { get; set; } = [];
}

public sealed class ImportPageViewModel
{
    [Required]
    [StringLength(80)]
    [Display(Name = "Plataforma de origen")]
    public string OrigenPlataforma { get; set; } = "BookTracker CSV";

    [Display(Name = "Archivo CSV (columnas: ISBN13,Titulo,Estado)")]
    public IFormFile? ArchivoCsv { get; set; }

    public IReadOnlyList<ImportacionBiblioteca> RecentImports { get; set; } = [];
}

/// <summary>
/// Grupo del desplegable "Fuente de adquisición" (S03). Cada grupo corresponde a un tipo_fuente
/// y declara con qué modalidades de ejemplar es coherente, para que la vista filtre las opciones.
/// </summary>
public sealed class FuenteAdquisicionGrupo
{
    public string Etiqueta { get; init; } = string.Empty;
    /// <summary>Modalidades separadas por espacio (FISICO, DIGITAL, SUSCRIPCION).</summary>
    public string Modalidades { get; init; } = string.Empty;
    public IReadOnlyList<SelectListItem> Fuentes { get; init; } = [];

    /// <summary>Orden, etiqueta y modalidades por tipo_fuente. Un tipo no listado se muestra en "Otras fuentes" para todas.</summary>
    public static readonly IReadOnlyList<(string Tipo, string Etiqueta, string Modalidades)> Tipos =
    [
        ("LIBRERIA", "Librerías", "FISICO"),
        ("TIENDA_EN_LINEA", "Tiendas en línea", "FISICO"),
        ("FERIA", "Ferias del libro", "FISICO"),
        ("PLATAFORMA_DIGITAL", "Plataformas digitales", "DIGITAL SUSCRIPCION"),
    ];
}
