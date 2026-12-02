using System.Globalization;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Catalog;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace BookTracker.Web.Services;

public sealed record CatalogRegistrationResult(
    bool Succeeded,
    string Message,
    int StatusCode,
    long? IdLibro = null,
    long? IdEdicion = null,
    long? ConflictingBookId = null);

public sealed record ServiceResult(bool Succeeded, string Message, long? EntityId = null);
public sealed record DigitalFileDownload(string FileName, string ContentType, byte[] Content, string Sha256Hex, bool IntegrityVerified);

public interface ICatalogLibraryService
{
    Task<CatalogSearchViewModel> SearchCatalogAsync(CatalogSearchViewModel filter, CancellationToken cancellationToken = default);
    Task<BookDetailsViewModel?> GetBookDetailsAsync(long idLibro, CancellationToken cancellationToken = default);
    Task<CatalogRegisterBookViewModel> BuildRegisterBookModelAsync(CatalogRegisterBookViewModel? input = null, CancellationToken cancellationToken = default);
    Task<CatalogRegistrationResult> RegisterBookWithEditionAsync(long actorUserId, CatalogRegisterBookViewModel model, CancellationToken cancellationToken = default);

    Task<LibraryDashboardViewModel> GetLibraryDashboardAsync(long userId, LibraryDashboardViewModel filter, CancellationToken cancellationToken = default);
    Task<ServiceResult> QuickAddEditionAsync(long userId, long idEdicion, long? idEstadoLectura, bool esFavorito, CancellationToken cancellationToken = default);
    Task<ServiceResult> UpdateEjemplarStatusAsync(long userId, long idEjemplar, long idEstadoLectura, bool? esFavorito, CancellationToken cancellationToken = default);

    Task<ServiceResult> CreateEstanteAsync(long userId, string nombreEstante, bool esPublico, CancellationToken cancellationToken = default);
    Task<ServiceResult> AssignEjemplarToEstanteAsync(long userId, long idEjemplar, long idEstante, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateColeccionAsync(long userId, string nombreColeccion, bool esPublica, CancellationToken cancellationToken = default);
    Task<ServiceResult> AssignEjemplarToColeccionAsync(long userId, long idEjemplar, long idColeccion, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateEtiquetaAsync(long userId, string nombreEtiqueta, string colorHex, CancellationToken cancellationToken = default);
    Task<ServiceResult> AssignEtiquetaToEjemplarAsync(long userId, long idEjemplar, long idEtiqueta, CancellationToken cancellationToken = default);

    Task<AcquireEditionViewModel> BuildAcquireModelAsync(long userId, long? idEdicion, AcquireEditionViewModel? input = null, CancellationToken cancellationToken = default);
    Task<ServiceResult> RegisterAcquisitionAsync(long userId, AcquireEditionViewModel model, CancellationToken cancellationToken = default);
    Task<DigitalFileDownload?> DownloadDigitalFileAsync(long userId, long idArchivoDigital, CancellationToken cancellationToken = default);

    Task<ServiceResult> AddWishlistItemAsync(long userId, long idLibro, int prioridad, string? notaDeseo, CancellationToken cancellationToken = default);
    Task<ServiceResult> RemoveWishlistItemAsync(long userId, long idWishlistItem, CancellationToken cancellationToken = default);

    Task<ImportPageViewModel> GetImportPageAsync(long userId, CancellationToken cancellationToken = default);
    Task<ServiceResult> ImportLibraryCsvAsync(long userId, string origenPlataforma, string fileName, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ServiceResult> RetryImportRowAsync(long userId, long idDetalleImportacion, string correctedIsbn13, CancellationToken cancellationToken = default);
}

public sealed class CatalogLibraryService : ICatalogLibraryService
{
    private const long MaxDigitalFileBytes = 100L * 1024 * 1024;
    private static readonly Regex HexColorRegex = new(@"^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

    private readonly BookTrackerContext _db;
    private readonly IIsbnValidatorService _isbn;
    private readonly IClock _clock;
    private readonly IWebHostEnvironment _env;

    public CatalogLibraryService(
        BookTrackerContext db,
        IIsbnValidatorService isbn,
        IClock clock,
        IWebHostEnvironment env)
    {
        _db = db;
        _isbn = isbn;
        _clock = clock;
        _env = env;
    }

    public async Task<CatalogSearchViewModel> SearchCatalogAsync(CatalogSearchViewModel filter, CancellationToken cancellationToken = default)
    {
        // Fase 1: solo los IDs de los 60 libros más recientes que cumplen los filtros (consulta ligera).
        // Para que la búsqueda siga siendo rápida con 100,000 libros (RNF-A-15):
        // - los autores se resuelven primero en su catálogo (tabla pequeña) y luego se filtra por id_autor;
        // - el ISBN solo se busca si el texto trae dígitos, y un ISBN completo usa el índice único (igualdad).
        var query = _db.Libro.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var term = filter.Q.Trim().ToLowerInvariant();
            var cleanIsbn = _isbn.Normalize(term);

            Expression<Func<Libro, bool>> textPredicate = l => l.TituloOriginal.ToLower().Contains(term);

            var authorIds = await _db.Autor
                .Where(a => (a.Nombre + " " + a.ApellidoPaterno).ToLower().Contains(term))
                .Select(a => a.IdAutor)
                .ToListAsync(cancellationToken);
            if (authorIds.Count > 0)
            {
                textPredicate = OrElse(textPredicate, l => l.LibroAutor.Any(la => authorIds.Contains(la.IdAutor)));
            }

            if (cleanIsbn.Any(char.IsDigit))
            {
                Expression<Func<Edicion, bool>> isbnPredicate = cleanIsbn.Length switch
                {
                    13 => e => e.Isbn13 == cleanIsbn,
                    10 => e => e.Isbn10 == cleanIsbn,
                    _ => e => e.Isbn13.Contains(cleanIsbn) || (e.Isbn10 != null && e.Isbn10.Contains(cleanIsbn))
                };
                // Primero se obtienen los libros cuyo ISBN coincide (con ISBN completo se usa el índice único) para no
                // evaluar una subconsulta por cada libro. La página muestra 60, así que basta con los 1,000 más recientes.
                var isbnBookIds = await _db.Edicion
                    .Where(isbnPredicate)
                    .Select(e => e.IdLibro)
                    .Distinct()
                    .OrderByDescending(id => id)
                    .Take(1000)
                    .ToListAsync(cancellationToken);
                if (isbnBookIds.Count > 0)
                {
                    textPredicate = OrElse(textPredicate, l => isbnBookIds.Contains(l.IdLibro));
                }
            }

            query = query.Where(textPredicate);
        }

        if (filter.IdGenero.HasValue)
        {
            query = query.Where(l => l.LibroGenero.Any(lg => lg.IdGenero == filter.IdGenero.Value));
        }

        if (filter.IdEditorial.HasValue)
        {
            query = query.Where(l => l.Edicion.Any(e => e.IdEditorial == filter.IdEditorial.Value));
        }

        if (filter.IdFormatoLibro.HasValue)
        {
            query = query.Where(l => l.Edicion.Any(e => e.IdFormatoLibro == filter.IdFormatoLibro.Value));
        }

        if (filter.AnioDesde.HasValue)
        {
            query = query.Where(l => l.AnioPublicacionOriginal >= filter.AnioDesde.Value);
        }

        if (filter.AnioHasta.HasValue)
        {
            query = query.Where(l => l.AnioPublicacionOriginal <= filter.AnioHasta.Value);
        }

        var pageIds = await query
            .OrderByDescending(l => l.IdLibro)
            .Select(l => l.IdLibro)
            .Take(60)
            .ToListAsync(cancellationToken);

        // Fase 2: datos completos (autores, géneros, series y ediciones) solo de esos 60 libros.
        List<Libro> books = pageIds.Count == 0
            ? []
            : await _db.Libro
                .AsNoTracking()
                .Where(l => pageIds.Contains(l.IdLibro))
                .Include(l => l.LibroAutor)
                    .ThenInclude(la => la.IdAutorNavigation)
                .Include(l => l.LibroGenero)
                    .ThenInclude(lg => lg.IdGeneroNavigation)
                .Include(l => l.LibroSerie)
                    .ThenInclude(ls => ls.IdSerieLibroNavigation)
                .Include(l => l.Edicion)
                    .ThenInclude(e => e.IdEditorialNavigation)
                .Include(l => l.Edicion)
                    .ThenInclude(e => e.IdFormatoLibroNavigation)
                .Include(l => l.Edicion)
                    .ThenInclude(e => e.IdIdiomaNavigation)
                .AsSplitQuery()
                .OrderByDescending(l => l.IdLibro)
                .ToListAsync(cancellationToken);

        return new CatalogSearchViewModel
        {
            Q = filter.Q,
            IdGenero = filter.IdGenero,
            IdEditorial = filter.IdEditorial,
            IdFormatoLibro = filter.IdFormatoLibro,
            AnioDesde = filter.AnioDesde,
            AnioHasta = filter.AnioHasta,
            Books = books.Select(MapBookCard).ToList(),
            Generos = await _db.Genero.OrderBy(g => g.NombreGenero)
                .Select(g => new SelectListItem(g.NombreGenero, g.IdGenero.ToString())).ToListAsync(cancellationToken),
            Editoriales = await _db.Editorial.OrderBy(e => e.NombreEditorial)
                .Select(e => new SelectListItem(e.NombreEditorial, e.IdEditorial.ToString())).ToListAsync(cancellationToken),
            Formatos = await _db.FormatoLibro.OrderBy(f => f.NombreFormato)
                .Select(f => new SelectListItem(f.NombreFormato, f.IdFormatoLibro.ToString())).ToListAsync(cancellationToken)
        };
    }

    public async Task<BookDetailsViewModel?> GetBookDetailsAsync(long idLibro, CancellationToken cancellationToken = default)
    {
        var libro = await _db.Libro
            .AsNoTracking()
            .Include(l => l.LibroAutor).ThenInclude(la => la.IdAutorNavigation)
            .Include(l => l.LibroGenero).ThenInclude(lg => lg.IdGeneroNavigation)
            .Include(l => l.LibroSerie).ThenInclude(ls => ls.IdSerieLibroNavigation)
            .Include(l => l.Edicion).ThenInclude(e => e.IdEditorialNavigation)
            .Include(l => l.Edicion).ThenInclude(e => e.IdFormatoLibroNavigation)
            .Include(l => l.Edicion).ThenInclude(e => e.IdIdiomaNavigation)
            .FirstOrDefaultAsync(l => l.IdLibro == idLibro, cancellationToken);

        if (libro is null)
        {
            return null;
        }

        var estados = await _db.EstadoLectura
            .OrderBy(e => e.IdEstadoLectura)
            .Select(e => new SelectListItem(e.NombreEstado, e.IdEstadoLectura.ToString()))
            .ToListAsync(cancellationToken);

        return new BookDetailsViewModel
        {
            Book = MapBookCard(libro),
            EstadosLectura = estados
        };
    }

    public async Task<CatalogRegisterBookViewModel> BuildRegisterBookModelAsync(
        CatalogRegisterBookViewModel? input = null,
        CancellationToken cancellationToken = default)
    {
        var vm = input ?? new CatalogRegisterBookViewModel();
        vm.Autores = await _db.Autor
            .OrderBy(a => a.ApellidoPaterno).ThenBy(a => a.Nombre)
            .Select(a => new SelectListItem($"{a.Nombre} {a.ApellidoPaterno}", a.IdAutor.ToString()))
            .ToListAsync(cancellationToken);

        vm.TiposColaborador = await _db.TipoColaborador
            .OrderBy(t => t.IdTipoColaborador)
            .Select(t => new SelectListItem(t.NombreTipo, t.IdTipoColaborador.ToString()))
            .ToListAsync(cancellationToken);

        vm.Generos = await _db.Genero
            .OrderBy(g => g.NombreGenero)
            .Select(g => new SelectListItem(g.NombreGenero, g.IdGenero.ToString()))
            .ToListAsync(cancellationToken);

        vm.Series = await _db.SerieLibro
            .OrderBy(s => s.NombreSerie)
            .Select(s => new SelectListItem(s.NombreSerie, s.IdSerieLibro.ToString()))
            .ToListAsync(cancellationToken);

        vm.Editoriales = await _db.Editorial
            .OrderBy(e => e.NombreEditorial)
            .Select(e => new SelectListItem(e.NombreEditorial, e.IdEditorial.ToString()))
            .ToListAsync(cancellationToken);

        vm.Idiomas = await _db.Idioma
            .OrderBy(i => i.IdIdioma)
            .Select(i => new SelectListItem(i.NombreIdioma, i.IdIdioma.ToString()))
            .ToListAsync(cancellationToken);

        vm.Formatos = await _db.FormatoLibro
            .OrderBy(f => f.IdFormatoLibro)
            .Select(f => new SelectListItem(f.NombreFormato, f.IdFormatoLibro.ToString()))
            .ToListAsync(cancellationToken);

        return vm;
    }

    public async Task<CatalogRegistrationResult> RegisterBookWithEditionAsync(
        long actorUserId,
        CatalogRegisterBookViewModel model,
        CancellationToken cancellationToken = default)
    {
        var isbn13Check = _isbn.Validate(model.Isbn13);
        if (!isbn13Check.IsValid || isbn13Check.Format != "ISBN-13" || isbn13Check.NormalizedIsbn is null)
        {
            return new CatalogRegistrationResult(
                false,
                isbn13Check.ErrorMessage ?? "ISBN-13 matemáticamente inválido.",
                StatusCodes.Status422UnprocessableEntity);
        }

        string? normalizedIsbn10 = null;
        if (!string.IsNullOrWhiteSpace(model.Isbn10))
        {
            var isbn10Check = _isbn.Validate(model.Isbn10);
            if (!isbn10Check.IsValid || isbn10Check.Format != "ISBN-10")
            {
                return new CatalogRegistrationResult(
                    false,
                    isbn10Check.ErrorMessage ?? "ISBN-10 matemáticamente inválido.",
                    StatusCodes.Status422UnprocessableEntity);
            }
            normalizedIsbn10 = isbn10Check.NormalizedIsbn;
        }

        var existingEdition = await _db.Edicion
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(e => e.Isbn13 == isbn13Check.NormalizedIsbn, cancellationToken);

        if (existingEdition is not null)
        {
            return new CatalogRegistrationResult(
                false,
                $"Ya existe una edición registrada con el ISBN-13 {isbn13Check.NormalizedIsbn}. Puedes vincularla directamente a tu biblioteca.",
                StatusCodes.Status409Conflict,
                ConflictingBookId: existingEdition.IdLibro);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var libro = new Libro
        {
            TituloOriginal = model.TituloOriginal.Trim(),
            AnioPublicacionOriginal = model.AnioPublicacionOriginal,
            Sinopsis = string.IsNullOrWhiteSpace(model.Sinopsis) ? null : model.Sinopsis.Trim(),
            Descripcion = $"Obra catalogada con ISBN {isbn13Check.NormalizedIsbn} por usuario #{actorUserId}"
        };
        _db.Libro.Add(libro);
        await _db.SaveChangesAsync(cancellationToken);

        _db.LibroAutor.Add(new LibroAutor
        {
            IdLibro = libro.IdLibro,
            IdAutor = model.IdAutor,
            IdTipoColaborador = model.IdTipoColaborador,
            OrdenCredito = 1
        });

        _db.LibroGenero.Add(new LibroGenero
        {
            IdLibro = libro.IdLibro,
            IdGenero = model.IdGenero
        });

        if (model.IdSerieLibro.HasValue && model.NumeroVolumen is > 0)
        {
            _db.LibroSerie.Add(new LibroSerie
            {
                IdLibro = libro.IdLibro,
                IdSerieLibro = model.IdSerieLibro.Value,
                NumeroVolumen = model.NumeroVolumen.Value
            });
        }

        var edicion = new Edicion
        {
            IdLibro = libro.IdLibro,
            IdEditorial = model.IdEditorial,
            IdIdioma = model.IdIdioma,
            IdFormatoLibro = model.IdFormatoLibro,
            Isbn10 = normalizedIsbn10,
            Isbn13 = isbn13Check.NormalizedIsbn,
            AnioEdicion = model.AnioEdicion,
            NumeroPaginas = model.NumeroPaginas,
            UrlPortada = string.IsNullOrWhiteSpace(model.UrlPortada) ? null : model.UrlPortada.Trim(),
            Descripcion = $"Edición {isbn13Check.NormalizedIsbn}"
        };
        _db.Edicion.Add(edicion);
        await _db.SaveChangesAsync(cancellationToken);

        _db.AuditoriaTransaccion.Add(new AuditoriaTransaccion
        {
            IdUsuario = actorUserId,
            NombreTabla = "libro",
            IdRegistroAfectado = libro.IdLibro,
            TipoOperacion = "INSERT",
            FechaOperacion = _clock.UtcNow,
            Descripcion = $"Catalogación S02: libro '{libro.TituloOriginal}' + edición ISBN-13 {edicion.Isbn13}"
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new CatalogRegistrationResult(
            true,
            $"Obra '{libro.TituloOriginal}' y edición ISBN-13 {edicion.Isbn13} registradas exitosamente.",
            StatusCodes.Status201Created,
            libro.IdLibro,
            edicion.IdEdicion);
    }

    public async Task<LibraryDashboardViewModel> GetLibraryDashboardAsync(
        long userId,
        LibraryDashboardViewModel filter,
        CancellationToken cancellationToken = default)
    {
        var query = _db.EjemplarUsuario
            .AsNoTracking()
            .Where(e => e.IdUsuario == userId)
            .Include(e => e.IdEdicionNavigation).ThenInclude(ed => ed.IdLibroNavigation).ThenInclude(l => l.LibroAutor).ThenInclude(la => la.IdAutorNavigation)
            .Include(e => e.IdEdicionNavigation).ThenInclude(ed => ed.IdEditorialNavigation)
            .Include(e => e.IdEdicionNavigation).ThenInclude(ed => ed.IdFormatoLibroNavigation)
            .Include(e => e.IdEstadoLecturaNavigation)
            .Include(e => e.EstanteEjemplar).ThenInclude(ee => ee.IdEstanteNavigation)
            .Include(e => e.ColeccionEjemplar).ThenInclude(ce => ce.IdColeccionNavigation)
            .Include(e => e.EtiquetaEjemplar).ThenInclude(te => te.IdEtiquetaNavigation)
            .Include(e => e.CopiaFisica).ThenInclude(cf => cf!.IdUbicacionFisicaNavigation)
            .Include(e => e.ArchivoDigital)
            .Include(e => e.Adquisicion).ThenInclude(a => a.IdFuenteAdquisicionNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var term = filter.Q.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.IdEdicionNavigation.IdLibroNavigation.TituloOriginal.ToLower().Contains(term) ||
                e.IdEdicionNavigation.Isbn13.Contains(term));
        }

        if (filter.IdEstadoLectura.HasValue)
        {
            query = query.Where(e => e.IdEstadoLectura == filter.IdEstadoLectura.Value);
        }

        if (filter.SoloFavoritos)
        {
            query = query.Where(e => e.EsFavorito);
        }

        if (filter.IdEstante.HasValue)
        {
            query = query.Where(e => e.EstanteEjemplar.Any(ee => ee.IdEstante == filter.IdEstante.Value));
        }

        if (filter.IdColeccion.HasValue)
        {
            query = query.Where(e => e.ColeccionEjemplar.Any(ce => ce.IdColeccion == filter.IdColeccion.Value));
        }

        if (filter.IdEtiqueta.HasValue)
        {
            query = query.Where(e => e.EtiquetaEjemplar.Any(te => te.IdEtiqueta == filter.IdEtiqueta.Value));
        }

        var rawItems = await query
            .OrderByDescending(e => e.IdEjemplarUsuario)
            .ToListAsync(cancellationToken);

        var items = rawItems.Select(e =>
        {
            var ed = e.IdEdicionNavigation;
            var book = ed.IdLibroNavigation;
            var authors = string.Join(", ", book.LibroAutor.OrderBy(la => la.OrdenCredito)
                .Select(la => $"{la.IdAutorNavigation.Nombre} {la.IdAutorNavigation.ApellidoPaterno}"));

            string? physicalSummary = null;
            if (e.CopiaFisica is not null)
            {
                var loc = e.CopiaFisica.IdUbicacionFisicaNavigation?.NombreUbicacion ?? "Sin ubicación";
                physicalSummary = $"{e.CopiaFisica.EstadoConservacion} · {loc}";
            }

            string? acqSummary = null;
            var lastAcq = e.Adquisicion.OrderByDescending(a => a.FechaAdquisicion).FirstOrDefault();
            if (lastAcq is not null)
            {
                acqSummary = $"{lastAcq.TipoAdquisicion} ({lastAcq.IdFuenteAdquisicionNavigation.NombreFuente})";
            }

            return new LibraryItemViewModel
            {
                IdEjemplarUsuario = e.IdEjemplarUsuario,
                IdLibro = book.IdLibro,
                IdEdicion = ed.IdEdicion,
                TituloLibro = book.TituloOriginal,
                Autores = string.IsNullOrWhiteSpace(authors) ? "Autor no especificado" : authors,
                Isbn13 = ed.Isbn13,
                UrlPortada = ed.UrlPortada,
                Formato = ed.IdFormatoLibroNavigation.NombreFormato,
                Editorial = ed.IdEditorialNavigation.NombreEditorial,
                IdEstadoLectura = e.IdEstadoLectura,
                EstadoCodigo = e.IdEstadoLecturaNavigation.CodigoEstado,
                EstadoNombre = e.IdEstadoLecturaNavigation.NombreEstado,
                EsFavorito = e.EsFavorito,
                FechaAlta = e.FechaAltaBiblioteca,
                Estantes = e.EstanteEjemplar.Select(x => x.IdEstanteNavigation.NombreEstante).ToList(),
                Colecciones = e.ColeccionEjemplar.Select(x => x.IdColeccionNavigation.NombreColeccion).ToList(),
                Etiquetas = e.EtiquetaEjemplar.Select(x => x.IdEtiquetaNavigation.NombreEtiqueta).ToList(),
                CopiaFisicaResumen = physicalSummary,
                IdArchivoDigital = e.ArchivoDigital?.IdArchivoDigital,
                ArchivoDigitalResumen = e.ArchivoDigital is null ? null : $"{e.ArchivoDigital.FormatoArchivo} ({e.ArchivoDigital.TamanoBytes} bytes)",
                ArchivoHashSha256 = e.ArchivoDigital?.HashSha256,
                AdquisicionResumen = acqSummary
            };
        }).ToList();

        return new LibraryDashboardViewModel
        {
            Q = filter.Q,
            IdEstadoLectura = filter.IdEstadoLectura,
            IdEstante = filter.IdEstante,
            IdColeccion = filter.IdColeccion,
            IdEtiqueta = filter.IdEtiqueta,
            SoloFavoritos = filter.SoloFavoritos,
            Items = items,
            Estantes = await _db.Estante.Where(x => x.IdUsuario == userId).OrderBy(x => x.NombreEstante).ToListAsync(cancellationToken),
            Colecciones = await _db.Coleccion.Where(x => x.IdUsuario == userId).OrderBy(x => x.NombreColeccion).ToListAsync(cancellationToken),
            Etiquetas = await _db.Etiqueta.Where(x => x.IdUsuario == userId).OrderBy(x => x.NombreEtiqueta).ToListAsync(cancellationToken),
            Wishlist = await _db.WishlistItem.Include(w => w.IdLibroNavigation)
                .Where(w => w.IdUsuario == userId)
                .OrderBy(w => w.Prioridad)
                .ToListAsync(cancellationToken),
            EstadosLectura = await _db.EstadoLectura.OrderBy(s => s.IdEstadoLectura)
                .Select(s => new SelectListItem(s.NombreEstado, s.IdEstadoLectura.ToString())).ToListAsync(cancellationToken),
            AvailableEditions = await _db.Edicion.Include(e => e.IdLibroNavigation)
                .OrderBy(e => e.IdLibroNavigation.TituloOriginal)
                .Select(e => new SelectListItem($"{e.IdLibroNavigation.TituloOriginal} ({e.Isbn13})", e.IdEdicion.ToString()))
                .ToListAsync(cancellationToken),
            AvailableBooks = await _db.Libro.OrderBy(l => l.TituloOriginal)
                .Select(l => new SelectListItem(l.TituloOriginal, l.IdLibro.ToString()))
                .ToListAsync(cancellationToken)
        };
    }

    public async Task<ServiceResult> QuickAddEditionAsync(
        long userId,
        long idEdicion,
        long? idEstadoLectura,
        bool esFavorito,
        CancellationToken cancellationToken = default)
    {
        var edicion = await _db.Edicion.FirstOrDefaultAsync(e => e.IdEdicion == idEdicion, cancellationToken);
        if (edicion is null)
        {
            return new ServiceResult(false, "Edición no encontrada en el catálogo.");
        }

        var existing = await _db.EjemplarUsuario
            .FirstOrDefaultAsync(e => e.IdUsuario == userId && e.IdEdicion == idEdicion, cancellationToken);
        if (existing is not null)
        {
            return new ServiceResult(true, "Esta edición ya forma parte de tu biblioteca.", existing.IdEjemplarUsuario);
        }

        var estadoId = idEstadoLectura ?? await _db.EstadoLectura
            .OrderBy(s => s.IdEstadoLectura)
            .Select(s => s.IdEstadoLectura)
            .FirstAsync(cancellationToken);

        var ejemplar = new EjemplarUsuario
        {
            IdUsuario = userId,
            IdEdicion = idEdicion,
            IdEstadoLectura = estadoId,
            EsFavorito = esFavorito,
            FechaAltaBiblioteca = DateOnly.FromDateTime(_clock.UtcNow),
            Descripcion = $"Ejemplar añadido desde catálogo (ISBN {edicion.Isbn13})"
        };
        _db.EjemplarUsuario.Add(ejemplar);
        await _db.SaveChangesAsync(cancellationToken);

        return new ServiceResult(true, "Libro agregado a tu biblioteca personal.", ejemplar.IdEjemplarUsuario);
    }

    public async Task<ServiceResult> UpdateEjemplarStatusAsync(
        long userId,
        long idEjemplar,
        long idEstadoLectura,
        bool? esFavorito,
        CancellationToken cancellationToken = default)
    {
        var ejemplar = await _db.EjemplarUsuario
            .FirstOrDefaultAsync(e => e.IdEjemplarUsuario == idEjemplar && e.IdUsuario == userId, cancellationToken);

        if (ejemplar is null)
        {
            return new ServiceResult(false, "Ejemplar no encontrado en tu biblioteca.");
        }

        ejemplar.IdEstadoLectura = idEstadoLectura;
        if (esFavorito.HasValue)
        {
            ejemplar.EsFavorito = esFavorito.Value;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Estado de lectura actualizado.");
    }

    public async Task<ServiceResult> CreateEstanteAsync(long userId, string nombreEstante, bool esPublico, CancellationToken cancellationToken = default)
    {
        var clean = nombreEstante.Trim();
        if (string.IsNullOrWhiteSpace(clean)) return new ServiceResult(false, "Nombre de estante requerido.");
        if (await _db.Estante.IgnoreQueryFilters().AnyAsync(x => x.IdUsuario == userId && x.NombreEstante == clean, cancellationToken))
        {
            return new ServiceResult(false, $"Ya tienes un estante llamado '{clean}'.");
        }

        var est = new Estante { IdUsuario = userId, NombreEstante = clean, EsPublico = esPublico };
        _db.Estante.Add(est);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Estante '{clean}' creado.", est.IdEstante);
    }

    public async Task<ServiceResult> AssignEjemplarToEstanteAsync(long userId, long idEjemplar, long idEstante, CancellationToken cancellationToken = default)
    {
        var ownsBook = await _db.EjemplarUsuario.AnyAsync(e => e.IdEjemplarUsuario == idEjemplar && e.IdUsuario == userId, cancellationToken);
        var ownsShelf = await _db.Estante.AnyAsync(s => s.IdEstante == idEstante && s.IdUsuario == userId, cancellationToken);
        if (!ownsBook || !ownsShelf) return new ServiceResult(false, "Ejemplar o estante inválido.");

        if (!await _db.EstanteEjemplar.IgnoreQueryFilters().AnyAsync(x => x.IdEstante == idEstante && x.IdEjemplarUsuario == idEjemplar, cancellationToken))
        {
            var nextOrder = (await _db.EstanteEjemplar.Where(x => x.IdEstante == idEstante).MaxAsync(x => (int?)x.OrdenEstante, cancellationToken) ?? 0) + 1;
            _db.EstanteEjemplar.Add(new EstanteEjemplar
            {
                IdEstante = idEstante,
                IdEjemplarUsuario = idEjemplar,
                OrdenEstante = nextOrder
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return new ServiceResult(true, "Ejemplar asignado al estante.");
    }

    public async Task<ServiceResult> CreateColeccionAsync(long userId, string nombreColeccion, bool esPublica, CancellationToken cancellationToken = default)
    {
        var clean = nombreColeccion.Trim();
        if (string.IsNullOrWhiteSpace(clean)) return new ServiceResult(false, "Nombre de colección requerido.");
        if (await _db.Coleccion.IgnoreQueryFilters().AnyAsync(x => x.IdUsuario == userId && x.NombreColeccion == clean, cancellationToken))
        {
            return new ServiceResult(false, $"Ya tienes una colección llamada '{clean}'.");
        }

        var col = new Coleccion { IdUsuario = userId, NombreColeccion = clean, EsPublica = esPublica };
        _db.Coleccion.Add(col);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Colección '{clean}' creada.", col.IdColeccion);
    }

    public async Task<ServiceResult> AssignEjemplarToColeccionAsync(long userId, long idEjemplar, long idColeccion, CancellationToken cancellationToken = default)
    {
        var ownsBook = await _db.EjemplarUsuario.AnyAsync(e => e.IdEjemplarUsuario == idEjemplar && e.IdUsuario == userId, cancellationToken);
        var ownsCol = await _db.Coleccion.AnyAsync(c => c.IdColeccion == idColeccion && c.IdUsuario == userId, cancellationToken);
        if (!ownsBook || !ownsCol) return new ServiceResult(false, "Ejemplar o colección inválida.");

        if (!await _db.ColeccionEjemplar.IgnoreQueryFilters().AnyAsync(x => x.IdColeccion == idColeccion && x.IdEjemplarUsuario == idEjemplar, cancellationToken))
        {
            _db.ColeccionEjemplar.Add(new ColeccionEjemplar
            {
                IdColeccion = idColeccion,
                IdEjemplarUsuario = idEjemplar
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return new ServiceResult(true, "Ejemplar agregado a la colección.");
    }

    public async Task<ServiceResult> CreateEtiquetaAsync(long userId, string nombreEtiqueta, string colorHex, CancellationToken cancellationToken = default)
    {
        var clean = nombreEtiqueta.Trim();
        var hex = HexColorRegex.IsMatch(colorHex.Trim()) ? colorHex.Trim().ToUpperInvariant() : "#3B82F6";
        if (string.IsNullOrWhiteSpace(clean)) return new ServiceResult(false, "Nombre de etiqueta requerido.");

        if (await _db.Etiqueta.IgnoreQueryFilters().AnyAsync(x => x.IdUsuario == userId && x.NombreEtiqueta == clean, cancellationToken))
        {
            return new ServiceResult(false, $"Ya tienes una etiqueta llamada '{clean}'.");
        }

        var tag = new Etiqueta { IdUsuario = userId, NombreEtiqueta = clean, ColorHex = hex };
        _db.Etiqueta.Add(tag);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Etiqueta '{clean}' creada.", tag.IdEtiqueta);
    }

    public async Task<ServiceResult> AssignEtiquetaToEjemplarAsync(long userId, long idEjemplar, long idEtiqueta, CancellationToken cancellationToken = default)
    {
        var ownsBook = await _db.EjemplarUsuario.AnyAsync(e => e.IdEjemplarUsuario == idEjemplar && e.IdUsuario == userId, cancellationToken);
        var ownsTag = await _db.Etiqueta.AnyAsync(t => t.IdEtiqueta == idEtiqueta && t.IdUsuario == userId, cancellationToken);
        if (!ownsBook || !ownsTag) return new ServiceResult(false, "Ejemplar o etiqueta inválida.");

        if (!await _db.EtiquetaEjemplar.IgnoreQueryFilters().AnyAsync(x => x.IdEtiqueta == idEtiqueta && x.IdEjemplarUsuario == idEjemplar, cancellationToken))
        {
            _db.EtiquetaEjemplar.Add(new EtiquetaEjemplar
            {
                IdEtiqueta = idEtiqueta,
                IdEjemplarUsuario = idEjemplar
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return new ServiceResult(true, "Etiqueta asignada al ejemplar.");
    }

    public async Task<AcquireEditionViewModel> BuildAcquireModelAsync(
        long userId,
        long? idEdicion,
        AcquireEditionViewModel? input = null,
        CancellationToken cancellationToken = default)
    {
        var vm = input ?? new AcquireEditionViewModel();
        if (idEdicion.HasValue)
        {
            vm.IdEdicion = idEdicion.Value;
        }

        vm.Ediciones = await _db.Edicion
            .Include(e => e.IdLibroNavigation)
            .OrderBy(e => e.IdLibroNavigation.TituloOriginal)
            .Select(e => new SelectListItem($"{e.IdLibroNavigation.TituloOriginal} ({e.Isbn13})", e.IdEdicion.ToString()))
            .ToListAsync(cancellationToken);

        // Fuentes agrupadas por tipo (librerías, tiendas en línea, ferias, plataformas digitales);
        // la vista muestra solo los grupos coherentes con la modalidad elegida.
        var fuentes = await _db.FuenteAdquisicion
            .OrderBy(f => f.NombreFuente)
            .Select(f => new { f.IdFuenteAdquisicion, f.NombreFuente, f.TipoFuente })
            .ToListAsync(cancellationToken);
        var grupos = new List<FuenteAdquisicionGrupo>();
        foreach (var (tipo, etiqueta, modalidades) in FuenteAdquisicionGrupo.Tipos)
        {
            var items = fuentes
                .Where(f => string.Equals(f.TipoFuente, tipo, StringComparison.OrdinalIgnoreCase))
                .Select(f => new SelectListItem(f.NombreFuente, f.IdFuenteAdquisicion.ToString()))
                .ToList();
            if (items.Count > 0)
            {
                grupos.Add(new FuenteAdquisicionGrupo { Etiqueta = etiqueta, Modalidades = modalidades, Fuentes = items });
            }
        }
        var otras = fuentes
            .Where(f => !FuenteAdquisicionGrupo.Tipos.Any(t => string.Equals(t.Tipo, f.TipoFuente, StringComparison.OrdinalIgnoreCase)))
            .Select(f => new SelectListItem($"{f.NombreFuente} ({f.TipoFuente})", f.IdFuenteAdquisicion.ToString()))
            .ToList();
        if (otras.Count > 0)
        {
            grupos.Add(new FuenteAdquisicionGrupo { Etiqueta = "Otras fuentes", Modalidades = "FISICO DIGITAL SUSCRIPCION", Fuentes = otras });
        }
        vm.FuentesAgrupadas = grupos;
        vm.Fuentes = grupos.SelectMany(g => g.Fuentes).ToList();

        vm.Estados = await _db.EstadoLectura
            .OrderBy(s => s.IdEstadoLectura)
            .Select(s => new SelectListItem(s.NombreEstado, s.IdEstadoLectura.ToString()))
            .ToListAsync(cancellationToken);

        vm.Ubicaciones = await _db.UbicacionFisica
            .Where(u => u.IdUsuario == userId)
            .OrderBy(u => u.NombreUbicacion)
            .Select(u => new SelectListItem(u.NombreUbicacion, u.IdUbicacionFisica.ToString()))
            .ToListAsync(cancellationToken);

        vm.Suscripciones = await _db.SuscripcionLectura
            .Where(s => s.IdUsuario == userId)
            .OrderBy(s => s.NombrePlan)
            .Select(s => new SelectListItem($"{s.NombrePlan} ({s.EstadoSuscripcion})", s.IdSuscripcionLectura.ToString()))
            .ToListAsync(cancellationToken);

        return vm;
    }

    public async Task<ServiceResult> RegisterAcquisitionAsync(
        long userId,
        AcquireEditionViewModel model,
        CancellationToken cancellationToken = default)
    {
        var edicion = await _db.Edicion.FirstOrDefaultAsync(e => e.IdEdicion == model.IdEdicion, cancellationToken);
        if (edicion is null)
        {
            return new ServiceResult(false, "La edición seleccionada no existe en el catálogo.");
        }

        var modalidad = model.Modalidad.Trim().ToUpperInvariant();
        if (model.IdUbicacionFisica.HasValue)
        {
            var ownsLocation = await _db.UbicacionFisica.AnyAsync(
                u => u.IdUbicacionFisica == model.IdUbicacionFisica.Value && u.IdUsuario == userId,
                cancellationToken);
            if (!ownsLocation)
            {
                return new ServiceResult(false, "La ubicación física seleccionada no pertenece a tu cuenta.");
            }
        }

        if (model.IdSuscripcionLectura.HasValue)
        {
            var ownsSubscription = await _db.SuscripcionLectura.AnyAsync(
                s => s.IdSuscripcionLectura == model.IdSuscripcionLectura.Value && s.IdUsuario == userId,
                cancellationToken);
            if (!ownsSubscription)
            {
                return new ServiceResult(false, "La suscripción de lectura seleccionada no pertenece a tu cuenta.");
            }
        }

        byte[]? uploadedBytes = null;
        string? sha256Hex = null;
        string? safeExtension = null;

        if (modalidad == "DIGITAL")
        {
            if (model.ArchivoDigital is null || model.ArchivoDigital.Length <= 0)
            {
                return new ServiceResult(false, "Debes adjuntar el archivo digital (EPUB/PDF/AUDIO) para validar su SHA-256.");
            }
            if (model.ArchivoDigital.Length > MaxDigitalFileBytes)
            {
                return new ServiceResult(false, "El archivo digital supera el límite permitido de 100 MB.");
            }

            await using var ms = new MemoryStream();
            await model.ArchivoDigital.CopyToAsync(ms, cancellationToken);
            uploadedBytes = ms.ToArray();
            sha256Hex = Convert.ToHexStringLower(SHA256.HashData(uploadedBytes));
            safeExtension = Path.GetExtension(model.ArchivoDigital.FileName).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(safeExtension))
            {
                safeExtension = $".{model.FormatoArchivo.Trim().ToLowerInvariant()}";
            }
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var ejemplar = new EjemplarUsuario
        {
            IdUsuario = userId,
            IdEdicion = model.IdEdicion,
            IdEstadoLectura = model.IdEstadoLectura,
            EsFavorito = false,
            FechaAltaBiblioteca = DateOnly.FromDateTime(_clock.UtcNow),
            Descripcion = $"Ejemplar adquirido ({modalidad}) ISBN {edicion.Isbn13}"
        };
        _db.EjemplarUsuario.Add(ejemplar);
        await _db.SaveChangesAsync(cancellationToken);

        _db.Adquisicion.Add(new Adquisicion
        {
            IdEjemplarUsuario = ejemplar.IdEjemplarUsuario,
            IdFuenteAdquisicion = model.IdFuenteAdquisicion,
            TipoAdquisicion = model.TipoAdquisicion.Trim().ToUpperInvariant(),
            FechaAdquisicion = model.FechaAdquisicion,
            PrecioPagado = model.PrecioPagado ?? 0m,
            Moneda = model.Moneda.Trim().ToUpperInvariant()
        });

        if (modalidad == "FISICO")
        {
            var ubicacionId = model.IdUbicacionFisica;
            if (!ubicacionId.HasValue && !string.IsNullOrWhiteSpace(model.NuevaUbicacionNombre))
            {
                var ubi = new UbicacionFisica
                {
                    IdUsuario = userId,
                    NombreUbicacion = model.NuevaUbicacionNombre.Trim(),
                    ReferenciaEspacio = string.IsNullOrWhiteSpace(model.ReferenciaEspacio) ? null : model.ReferenciaEspacio.Trim()
                };
                _db.UbicacionFisica.Add(ubi);
                await _db.SaveChangesAsync(cancellationToken);
                ubicacionId = ubi.IdUbicacionFisica;
            }

            _db.CopiaFisica.Add(new CopiaFisica
            {
                IdEjemplarUsuario = ejemplar.IdEjemplarUsuario,
                IdUbicacionFisica = ubicacionId,
                EstadoConservacion = string.IsNullOrWhiteSpace(model.EstadoConservacion) ? "EXCELENTE" : model.EstadoConservacion.Trim().ToUpperInvariant(),
                EstaFirmado = model.EstaFirmado,
                CodigoInventario = string.IsNullOrWhiteSpace(model.CodigoInventario)
                    ? $"INV-U{userId}-{ejemplar.IdEjemplarUsuario}"
                    : model.CodigoInventario.Trim()
            });
        }
        else if (modalidad == "DIGITAL" && uploadedBytes is not null && sha256Hex is not null)
        {
            var dir = Path.Combine(_env.ContentRootPath, "App_Data", "DigitalLibrary");
            Directory.CreateDirectory(dir);
            var storedName = $"u{userId}_ej{ejemplar.IdEjemplarUsuario}_{sha256Hex[..12]}{safeExtension}";
            var fullPath = Path.Combine(dir, storedName);
            await File.WriteAllBytesAsync(fullPath, uploadedBytes, cancellationToken);

            _db.ArchivoDigital.Add(new ArchivoDigital
            {
                IdEjemplarUsuario = ejemplar.IdEjemplarUsuario,
                IdSuscripcionLectura = model.IdSuscripcionLectura,
                FormatoArchivo = model.FormatoArchivo.Trim().ToUpperInvariant(),
                RutaAlmacenamiento = fullPath,
                TamanoBytes = uploadedBytes.LongLength,
                HashSha256 = sha256Hex,
                Descripcion = $"Archivo verificado SHA-256 ({model.ArchivoDigital!.FileName})"
            });
        }
        else if (modalidad == "SUSCRIPCION")
        {
            var subId = model.IdSuscripcionLectura;
            if (!subId.HasValue)
            {
                var planName = string.IsNullOrWhiteSpace(model.NuevoPlanSuscripcion)
                    ? "Suscripción Digital"
                    : model.NuevoPlanSuscripcion.Trim();
                var sub = new SuscripcionLectura
                {
                    IdUsuario = userId,
                    IdFuenteAdquisicion = model.IdFuenteAdquisicion,
                    NombrePlan = planName,
                    EstadoSuscripcion = "ACTIVA",
                    FechaInicio = model.FechaAdquisicion
                };
                _db.SuscripcionLectura.Add(sub);
                await _db.SaveChangesAsync(cancellationToken);
                subId = sub.IdSuscripcionLectura;
            }

            _db.ArchivoDigital.Add(new ArchivoDigital
            {
                IdEjemplarUsuario = ejemplar.IdEjemplarUsuario,
                IdSuscripcionLectura = subId,
                FormatoArchivo = "STREAMING",
                RutaAlmacenamiento = $"subscription://{subId}/edicion/{edicion.IdEdicion}",
                TamanoBytes = 1,
                HashSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"sub:{subId}:ed:{edicion.IdEdicion}"))),
                Descripcion = "Acceso vinculado a suscripción de lectura"
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new ServiceResult(true, $"Adquisición ({modalidad}) registrada en tu biblioteca.", ejemplar.IdEjemplarUsuario);
    }

    public async Task<DigitalFileDownload?> DownloadDigitalFileAsync(
        long userId,
        long idArchivoDigital,
        CancellationToken cancellationToken = default)
    {
        var fileRow = await _db.ArchivoDigital
            .Include(a => a.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(a => a.IdArchivoDigital == idArchivoDigital && a.IdEjemplarUsuarioNavigation.IdUsuario == userId, cancellationToken);

        if (fileRow is null || !File.Exists(fileRow.RutaAlmacenamiento))
        {
            return null;
        }

        var bytes = await File.ReadAllBytesAsync(fileRow.RutaAlmacenamiento, cancellationToken);
        var actualHash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var valid = string.Equals(actualHash, fileRow.HashSha256, StringComparison.OrdinalIgnoreCase);

        return new DigitalFileDownload(
            Path.GetFileName(fileRow.RutaAlmacenamiento),
            "application/octet-stream",
            bytes,
            actualHash,
            valid);
    }

    public async Task<ServiceResult> AddWishlistItemAsync(
        long userId,
        long idLibro,
        int prioridad,
        string? notaDeseo,
        CancellationToken cancellationToken = default)
    {
        if (!await _db.Libro.AnyAsync(l => l.IdLibro == idLibro, cancellationToken))
        {
            return new ServiceResult(false, "Libro no encontrado.");
        }

        if (await _db.WishlistItem.IgnoreQueryFilters().AnyAsync(w => w.IdUsuario == userId && w.IdLibro == idLibro && w.Estatus == "ACTIVO", cancellationToken))
        {
            return new ServiceResult(true, "El libro ya se encuentra en tu lista de deseos.");
        }

        var item = new WishlistItem
        {
            IdUsuario = userId,
            IdLibro = idLibro,
            Prioridad = Math.Clamp(prioridad, 1, 5),
            NotaDeseo = string.IsNullOrWhiteSpace(notaDeseo) ? null : notaDeseo.Trim(),
            FechaAgregado = DateOnly.FromDateTime(_clock.UtcNow)
        };
        _db.WishlistItem.Add(item);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Libro agregado a tu lista de deseos.", item.IdWishlistItem);
    }

    public async Task<ServiceResult> RemoveWishlistItemAsync(long userId, long idWishlistItem, CancellationToken cancellationToken = default)
    {
        var item = await _db.WishlistItem.FirstOrDefaultAsync(w => w.IdWishlistItem == idWishlistItem && w.IdUsuario == userId, cancellationToken);
        if (item is null) return new ServiceResult(false, "Elemento no encontrado.");
        _db.WishlistItem.Remove(item);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Elemento removido de la lista de deseos (baja lógica).");
    }

    public async Task<ImportPageViewModel> GetImportPageAsync(long userId, CancellationToken cancellationToken = default)
    {
        var imports = await _db.ImportacionBiblioteca
            .Include(i => i.DetalleImportacion)
            .Where(i => i.IdUsuario == userId)
            .OrderByDescending(i => i.IdImportacionBiblioteca)
            .Take(15)
            .ToListAsync(cancellationToken);

        return new ImportPageViewModel { RecentImports = imports };
    }

    public async Task<ServiceResult> ImportLibraryCsvAsync(
        long userId,
        string origenPlataforma,
        string fileName,
        Stream csvStream,
        CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var rawLines = new List<string>();
        while (await reader.ReadLineAsync(cancellationToken) is string line)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                rawLines.Add(line);
            }
        }

        if (rawLines.Count == 0)
        {
            return new ServiceResult(false, "El archivo CSV está vacío.");
        }

        // Saltar encabezado si la primera columna contiene "isbn"
        var startIndex = rawLines[0].Contains("isbn", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        var dataLines = rawLines.Skip(startIndex).ToList();
        if (dataLines.Count == 0)
        {
            return new ServiceResult(false, "No se encontraron filas de datos en el CSV.");
        }

        var utcNow = _clock.UtcNow;
        var defaultStatusId = await _db.EstadoLectura.OrderBy(e => e.IdEstadoLectura).Select(e => e.IdEstadoLectura).FirstAsync(cancellationToken);
        var statusMap = await _db.EstadoLectura.ToDictionaryAsync(e => e.CodigoEstado.ToUpperInvariant(), e => e.IdEstadoLectura, cancellationToken);

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var importRow = new ImportacionBiblioteca
        {
            IdUsuario = userId,
            OrigenPlataforma = string.IsNullOrWhiteSpace(origenPlataforma) ? "CSV" : origenPlataforma.Trim(),
            NombreArchivo = Path.GetFileName(fileName),
            TotalFilas = dataLines.Count,
            FilasExitosas = 0,
            EstadoImportacion = "PROCESANDO",
            FechaImportacion = utcNow
        };
        _db.ImportacionBiblioteca.Add(importRow);
        await _db.SaveChangesAsync(cancellationToken);

        var successCount = 0;
        for (var i = 0; i < dataLines.Count; i++)
        {
            var rowNum = i + 1;
            var cols = dataLines[i].Split(',').Select(c => c.Trim().Trim('"')).ToArray();
            var rawIsbn = cols.Length > 0 ? cols[0] : string.Empty;
            var rawEstado = cols.Length > 2 ? cols[2].ToUpperInvariant() : "POR_LEER";

            var isbnCheck = _isbn.Validate(rawIsbn);
            if (!isbnCheck.IsValid || isbnCheck.Format != "ISBN-13" || isbnCheck.NormalizedIsbn is null)
            {
                _db.DetalleImportacion.Add(new DetalleImportacion
                {
                    IdImportacionBiblioteca = importRow.IdImportacionBiblioteca,
                    NumeroFila = rowNum,
                    ResultadoFila = "ERROR",
                    MensajeError = $"ISBN-13 inválido '{rawIsbn}'."
                });
                continue;
            }

            var edicion = await _db.Edicion.FirstOrDefaultAsync(e => e.Isbn13 == isbnCheck.NormalizedIsbn, cancellationToken);
            if (edicion is null)
            {
                _db.DetalleImportacion.Add(new DetalleImportacion
                {
                    IdImportacionBiblioteca = importRow.IdImportacionBiblioteca,
                    NumeroFila = rowNum,
                    ResultadoFila = "ERROR",
                    MensajeError = $"No existe edición catalogada con ISBN {isbnCheck.NormalizedIsbn}."
                });
                continue;
            }

            var existingEj = await _db.EjemplarUsuario
                .FirstOrDefaultAsync(e => e.IdUsuario == userId && e.IdEdicion == edicion.IdEdicion, cancellationToken);
            if (existingEj is not null)
            {
                _db.DetalleImportacion.Add(new DetalleImportacion
                {
                    IdImportacionBiblioteca = importRow.IdImportacionBiblioteca,
                    IdEjemplarUsuario = existingEj.IdEjemplarUsuario,
                    NumeroFila = rowNum,
                    ResultadoFila = "DUPLICADO",
                    MensajeError = $"La edición {edicion.Isbn13} ya existe en tu biblioteca."
                });
                continue;
            }

            var estadoId = statusMap.GetValueOrDefault(rawEstado, defaultStatusId);
            var ej = new EjemplarUsuario
            {
                IdUsuario = userId,
                IdEdicion = edicion.IdEdicion,
                IdEstadoLectura = estadoId,
                EsFavorito = false,
                FechaAltaBiblioteca = DateOnly.FromDateTime(utcNow),
                Descripcion = $"Importado desde {importRow.OrigenPlataforma} ({edicion.Isbn13})"
            };
            _db.EjemplarUsuario.Add(ej);
            await _db.SaveChangesAsync(cancellationToken);

            _db.DetalleImportacion.Add(new DetalleImportacion
            {
                IdImportacionBiblioteca = importRow.IdImportacionBiblioteca,
                IdEjemplarUsuario = ej.IdEjemplarUsuario,
                NumeroFila = rowNum,
                ResultadoFila = "EXITOSA",
                Descripcion = $"ISBN {edicion.Isbn13} importado correctamente"
            });
            successCount++;
        }

        importRow.FilasExitosas = successCount;
        importRow.EstadoImportacion = successCount == dataLines.Count
            ? "COMPLETADA"
            : successCount > 0 ? "COMPLETADA_CON_ERRORES" : "CON_ERRORES";

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new ServiceResult(true, $"Importación finalizada: {successCount}/{dataLines.Count} filas exitosas.", importRow.IdImportacionBiblioteca);
    }

    public async Task<ServiceResult> RetryImportRowAsync(
        long userId,
        long idDetalleImportacion,
        string correctedIsbn13,
        CancellationToken cancellationToken = default)
    {
        var detalle = await _db.DetalleImportacion
            .Include(d => d.IdImportacionBibliotecaNavigation)
            .FirstOrDefaultAsync(d =>
                d.IdDetalleImportacion == idDetalleImportacion &&
                d.IdImportacionBibliotecaNavigation.IdUsuario == userId,
                cancellationToken);

        if (detalle is null)
        {
            return new ServiceResult(false, "Detalle de importación no encontrado.");
        }

        var isbnCheck = _isbn.Validate(correctedIsbn13);
        if (!isbnCheck.IsValid || isbnCheck.Format != "ISBN-13" || isbnCheck.NormalizedIsbn is null)
        {
            return new ServiceResult(false, isbnCheck.ErrorMessage ?? "ISBN-13 corregido inválido.");
        }

        var edicion = await _db.Edicion.FirstOrDefaultAsync(e => e.Isbn13 == isbnCheck.NormalizedIsbn, cancellationToken);
        if (edicion is null)
        {
            return new ServiceResult(false, $"No existe edición catalogada con ISBN {isbnCheck.NormalizedIsbn}.");
        }

        var utcNow = _clock.UtcNow;
        var defaultStatusId = await _db.EstadoLectura.OrderBy(e => e.IdEstadoLectura).Select(e => e.IdEstadoLectura).FirstAsync(cancellationToken);

        var ej = await _db.EjemplarUsuario.FirstOrDefaultAsync(e => e.IdUsuario == userId && e.IdEdicion == edicion.IdEdicion, cancellationToken);
        if (ej is null)
        {
            ej = new EjemplarUsuario
            {
                IdUsuario = userId,
                IdEdicion = edicion.IdEdicion,
                IdEstadoLectura = defaultStatusId,
                EsFavorito = false,
                FechaAltaBiblioteca = DateOnly.FromDateTime(utcNow),
                Descripcion = $"Reintento CSV fila #{detalle.NumeroFila} ({edicion.Isbn13})"
            };
            _db.EjemplarUsuario.Add(ej);
            await _db.SaveChangesAsync(cancellationToken);
        }

        if (detalle.ResultadoFila != "EXITOSA")
        {
            detalle.IdImportacionBibliotecaNavigation.FilasExitosas++;
        }
        detalle.IdEjemplarUsuario = ej.IdEjemplarUsuario;
        detalle.ResultadoFila = "EXITOSA";
        detalle.MensajeError = null;
        detalle.Descripcion = $"Corregido a ISBN {edicion.Isbn13}";

        if (detalle.IdImportacionBibliotecaNavigation.FilasExitosas >= detalle.IdImportacionBibliotecaNavigation.TotalFilas)
        {
            detalle.IdImportacionBibliotecaNavigation.EstadoImportacion = "COMPLETADA";
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Fila #{detalle.NumeroFila} reintentada y agregada con ISBN {edicion.Isbn13}.");
    }

    /// <summary>Une dos condiciones con OR en una sola expresión traducible por EF Core.</summary>
    private static Expression<Func<T, bool>> OrElse<T>(Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
    {
        var rightBody = ReplacingExpressionVisitor.Replace(right.Parameters[0], left.Parameters[0], right.Body);
        return Expression.Lambda<Func<T, bool>>(Expression.OrElse(left.Body, rightBody), left.Parameters);
    }

    private static CatalogBookCardViewModel MapBookCard(Libro l)
    {
        var serie = l.LibroSerie.FirstOrDefault();
        return new CatalogBookCardViewModel
        {
            IdLibro = l.IdLibro,
            TituloOriginal = l.TituloOriginal,
            AnioPublicacionOriginal = l.AnioPublicacionOriginal,
            Sinopsis = l.Sinopsis,
            Autores = l.LibroAutor.OrderBy(la => la.OrdenCredito)
                .Select(la => $"{la.IdAutorNavigation.Nombre} {la.IdAutorNavigation.ApellidoPaterno}")
                .ToList(),
            Generos = l.LibroGenero.Select(lg => lg.IdGeneroNavigation.NombreGenero).ToList(),
            SerieInfo = serie is null ? null : $"{serie.IdSerieLibroNavigation.NombreSerie} (Vol. {serie.NumeroVolumen:0.##})",
            Ediciones = l.Edicion.Select(e => new CatalogEditionSummary
            {
                IdEdicion = e.IdEdicion,
                Isbn13 = e.Isbn13,
                Isbn10 = e.Isbn10,
                AnioEdicion = e.AnioEdicion,
                NumeroPaginas = e.NumeroPaginas,
                Editorial = e.IdEditorialNavigation.NombreEditorial,
                Formato = e.IdFormatoLibroNavigation.NombreFormato,
                Idioma = e.IdIdiomaNavigation.NombreIdioma,
                UrlPortada = e.UrlPortada
            }).ToList()
        };
    }
}
