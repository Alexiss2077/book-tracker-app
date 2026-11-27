using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Reading;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public interface IReviewService
{
    Task<ReviewsPortalViewModel> GetPortalAsync(long viewerUserId, long? idLibroFilter, CancellationToken cancellationToken = default);
    Task<SubmitReviewViewModel> BuildSubmitModelAsync(long userId, CancellationToken cancellationToken = default);
    Task<ServiceResult> SubmitReviewAndRatingAsync(long userId, SubmitReviewViewModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> ReactAsync(long userId, long idResena, string tipoReaccion, CancellationToken cancellationToken = default);
    Task<ServiceResult> AddCommentAsync(long userId, long idResena, string contenido, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeactivateReviewAsync(long actorUserId, bool canModerateAll, long idResena, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeactivateCommentAsync(long actorUserId, bool canModerateAll, long idResenaComentario, CancellationToken cancellationToken = default);
}

public sealed class ReviewService : IReviewService
{
    private static readonly HashSet<string> AllowedVisibilities = new(StringComparer.Ordinal) { "PUBLICO", "PRIVADO", "AMIGOS" };
    private static readonly HashSet<string> AllowedReactions = new(StringComparer.Ordinal) { "ME_GUSTA", "UTIL", "INSPIRADORA" };

    private readonly BookTrackerContext _db;
    private readonly IClock _clock;

    public ReviewService(BookTrackerContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<ReviewsPortalViewModel> GetPortalAsync(
        long viewerUserId,
        long? idLibroFilter,
        CancellationToken cancellationToken = default)
    {
        var followedAuthorIds = await _db.SeguimientoUsuario
            .AsNoTracking()
            .Where(s => s.IdUsuarioSeguidor == viewerUserId)
            .Select(s => s.IdUsuarioSeguido)
            .ToListAsync(cancellationToken);

        var resenasQuery = _db.Resena
            .AsNoTracking()
            .Include(r => r.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                    .ThenInclude(ej => ej.IdEdicionNavigation)
                        .ThenInclude(ed => ed.IdLibroNavigation)
            .Include(r => r.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                    .ThenInclude(ej => ej.IdUsuarioNavigation)
            .Include(r => r.IdCicloLecturaNavigation)
                .ThenInclude(c => c.Calificacion!)
                    .ThenInclude(cal => cal.CalificacionCriterio)
                        .ThenInclude(cc => cc.IdCriterioCalificacionNavigation)
            .Include(r => r.ResenaReaccion)
            .Include(r => r.ResenaComentario)
                .ThenInclude(rc => rc.IdUsuarioNavigation)
            .Where(r =>
                r.Visibilidad == "PUBLICO" ||
                r.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == viewerUserId ||
                (r.Visibilidad == "AMIGOS" && followedAuthorIds.Contains(r.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario)));

        if (idLibroFilter.HasValue)
        {
            resenasQuery = resenasQuery.Where(r => r.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibro == idLibroFilter.Value);
        }

        var rawReviews = await resenasQuery
            .OrderByDescending(r => r.FechaPublicacion)
            .Take(30)
            .ToListAsync(cancellationToken);

        var reviews = rawReviews.Select(r =>
        {
            var author = r.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuarioNavigation;
            var book = r.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation;
            var cal = r.IdCicloLecturaNavigation.Calificacion;

            return new ReviewCardViewModel
            {
                IdResena = r.IdResena,
                IdLibro = book.IdLibro,
                TituloLibro = book.TituloOriginal,
                AutorId = author.IdUsuario,
                AutorNombre = author.NombreUsuario,
                TituloResena = r.TituloResena,
                ContenidoResena = r.ContenidoResena,
                ContieneSpoilers = r.ContieneSpoilers,
                Visibilidad = r.Visibilidad,
                FechaPublicacion = r.FechaPublicacion,
                PuntajeGlobal = cal?.PuntajeGlobal,
                Criterios = cal?.CalificacionCriterio
                    .OrderBy(cc => cc.IdCriterioCalificacion)
                    .Select(cc => (cc.IdCriterioCalificacionNavigation.NombreCriterio, cc.PuntajeCriterio))
                    .ToList() ?? [],
                TotalMeGusta = r.ResenaReaccion.Count(x => x.TipoReaccion == "ME_GUSTA"),
                TotalUtil = r.ResenaReaccion.Count(x => x.TipoReaccion == "UTIL"),
                TotalInspiradora = r.ResenaReaccion.Count(x => x.TipoReaccion == "INSPIRADORA"),
                ReaccionUsuario = r.ResenaReaccion.FirstOrDefault(x => x.IdUsuario == viewerUserId)?.TipoReaccion,
                PuedeModerar = author.IdUsuario == viewerUserId,
                Comentarios = r.ResenaComentario
                    .OrderBy(c => c.FechaComentario)
                    .Select(c => new ReviewCommentItemViewModel
                    {
                        IdResenaComentario = c.IdResenaComentario,
                        IdUsuario = c.IdUsuario,
                        Autor = c.IdUsuarioNavigation.NombreUsuario,
                        Contenido = c.ContenidoComentario,
                        FechaComentario = c.FechaComentario,
                        PuedeDesactivar = c.IdUsuario == viewerUserId || author.IdUsuario == viewerUserId
                    })
                    .ToList()
            };
        }).ToList();

        // CU-B-03.4: Promedios de calificación por libro y por género
        var allRatings = await _db.Calificacion
            .AsNoTracking()
            .Include(c => c.IdCicloLecturaNavigation)
                .ThenInclude(ci => ci.IdEjemplarUsuarioNavigation)
                    .ThenInclude(ej => ej.IdEdicionNavigation)
                        .ThenInclude(ed => ed.IdLibroNavigation)
                            .ThenInclude(l => l.LibroGenero)
                                .ThenInclude(lg => lg.IdGeneroNavigation)
            .ToListAsync(cancellationToken);

        var bookAverages = allRatings
            .GroupBy(c => new
            {
                c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.IdLibro,
                c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal
            })
            .Select(g => new BookRatingAverageViewModel
            {
                IdLibro = g.Key.IdLibro,
                TituloLibro = g.Key.TituloOriginal,
                Generos = string.Join(", ", g.First().IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.LibroGenero.Select(lg => lg.IdGeneroNavigation.NombreGenero).Distinct()),
                PromedioGlobal = Math.Round(g.Average(x => x.PuntajeGlobal), 2),
                TotalCalificaciones = g.Count()
            })
            .OrderByDescending(b => b.PromedioGlobal)
            .ThenByDescending(b => b.TotalCalificaciones)
            .Take(12)
            .ToList();

        var genreAverages = allRatings
            .SelectMany(c => c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.LibroGenero
                .Select(lg => new { lg.IdGeneroNavigation.NombreGenero, c.PuntajeGlobal }))
            .GroupBy(x => x.NombreGenero)
            .Select(g => new GenreRatingAverageViewModel
            {
                Genero = g.Key,
                PromedioGenero = Math.Round(g.Average(x => x.PuntajeGlobal), 2),
                TotalCalificaciones = g.Count()
            })
            .OrderByDescending(g => g.PromedioGenero)
            .ToList();

        var userCycles = await _db.CicloLectura
            .AsNoTracking()
            .Include(c => c.IdEjemplarUsuarioNavigation)
                .ThenInclude(ej => ej.IdEdicionNavigation)
                    .ThenInclude(ed => ed.IdLibroNavigation)
            .Where(c => c.IdEjemplarUsuarioNavigation.IdUsuario == viewerUserId)
            .OrderByDescending(c => c.IdCicloLectura)
            .Select(c => new SelectListItem(
                $"{c.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal} (Lectura #{c.NumeroLectura})",
                c.IdCicloLectura.ToString()))
            .ToListAsync(cancellationToken);

        var libros = await _db.Libro
            .AsNoTracking()
            .OrderBy(l => l.TituloOriginal)
            .Select(l => new SelectListItem(l.TituloOriginal, l.IdLibro.ToString(), idLibroFilter == l.IdLibro))
            .ToListAsync(cancellationToken);

        return new ReviewsPortalViewModel
        {
            IdLibroFilter = idLibroFilter,
            NewReview = await BuildSubmitModelAsync(viewerUserId, cancellationToken),
            UserCycles = userCycles,
            Libros = libros,
            Reviews = reviews,
            BookAverages = bookAverages,
            GenreAverages = genreAverages
        };
    }

    public async Task<SubmitReviewViewModel> BuildSubmitModelAsync(long userId, CancellationToken cancellationToken = default)
    {
        var criterios = await _db.CriterioCalificacion
            .AsNoTracking()
            .OrderBy(c => c.IdCriterioCalificacion)
            .Select(c => new CriterionScoreInput
            {
                IdCriterioCalificacion = c.IdCriterioCalificacion,
                NombreCriterio = c.NombreCriterio
            })
            .ToListAsync(cancellationToken);

        return new SubmitReviewViewModel { Criterios = criterios };
    }

    public async Task<ServiceResult> SubmitReviewAndRatingAsync(
        long userId,
        SubmitReviewViewModel model,
        CancellationToken cancellationToken = default)
    {
        var ciclo = await _db.CicloLectura
            .Include(c => c.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(c => c.IdCicloLectura == model.IdCicloLectura &&
                                      c.IdEjemplarUsuarioNavigation.IdUsuario == userId, cancellationToken);
        if (ciclo is null)
        {
            return new ServiceResult(false, "El ciclo de lectura seleccionado no pertenece a tu cuenta.");
        }

        var vis = string.IsNullOrWhiteSpace(model.Visibilidad) ? "PUBLICO" : model.Visibilidad.Trim().ToUpperInvariant();
        if (!AllowedVisibilities.Contains(vis))
        {
            return new ServiceResult(false, "Visibilidad inválida (usa PUBLICO, PRIVADO o AMIGOS).");
        }

        var scoredCriteria = model.Criterios.Where(c => c.Puntaje is >= 1.0m and <= 5.0m).ToList();
        var globalScore = scoredCriteria.Count > 0
            ? Math.Round(scoredCriteria.Average(c => c.Puntaje!.Value), 2)
            : Math.Clamp(Math.Round(model.PuntajeGlobal, 2), 1.0m, 5.0m);

        var utcNow = _clock.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var calificacion = await _db.Calificacion
            .Include(c => c.CalificacionCriterio)
            .FirstOrDefaultAsync(c => c.IdCicloLectura == ciclo.IdCicloLectura, cancellationToken);

        if (calificacion is null)
        {
            calificacion = new Calificacion
            {
                IdCicloLectura = ciclo.IdCicloLectura,
                PuntajeGlobal = globalScore,
                FechaCalificacion = utcNow,
                Descripcion = "Calificación registrada desde portal B3"
            };
            _db.Calificacion.Add(calificacion);
            await _db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            calificacion.PuntajeGlobal = globalScore;
            calificacion.FechaCalificacion = utcNow;
        }

        foreach (var item in scoredCriteria)
        {
            var existingCrit = calificacion.CalificacionCriterio
                .FirstOrDefault(cc => cc.IdCriterioCalificacion == item.IdCriterioCalificacion);
            if (existingCrit is null)
            {
                _db.CalificacionCriterio.Add(new CalificacionCriterio
                {
                    IdCalificacion = calificacion.IdCalificacion,
                    IdCriterioCalificacion = item.IdCriterioCalificacion,
                    PuntajeCriterio = Math.Clamp(Math.Round(item.Puntaje!.Value, 2), 1.0m, 5.0m)
                });
            }
            else
            {
                existingCrit.PuntajeCriterio = Math.Clamp(Math.Round(item.Puntaje!.Value, 2), 1.0m, 5.0m);
            }
        }

        var resena = new Resena
        {
            IdCicloLectura = ciclo.IdCicloLectura,
            TituloResena = model.TituloResena.Trim(),
            ContenidoResena = model.ContenidoResena.Trim(),
            ContieneSpoilers = model.ContieneSpoilers,
            Visibilidad = vis,
            FechaPublicacion = utcNow
        };
        _db.Resena.Add(resena);

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new ServiceResult(true, $"Reseña '{resena.TituloResena}' ({vis}) guardada con puntaje {globalScore:0.00}/5.", resena.IdResena);
    }

    public async Task<ServiceResult> ReactAsync(
        long userId,
        long idResena,
        string tipoReaccion,
        CancellationToken cancellationToken = default)
    {
        var type = string.IsNullOrWhiteSpace(tipoReaccion) ? "ME_GUSTA" : tipoReaccion.Trim().ToUpperInvariant();
        if (!AllowedReactions.Contains(type))
        {
            return new ServiceResult(false, "Tipo de reacción inválido.");
        }

        var resena = await _db.Resena
            .Include(r => r.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(r => r.IdResena == idResena, cancellationToken);
        if (resena is null || (resena.Visibilidad == "PRIVADO" && resena.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario != userId))
        {
            return new ServiceResult(false, "Reseña no disponible para reaccionar.");
        }

        var existing = await _db.ResenaReaccion
            .FirstOrDefaultAsync(rr => rr.IdResena == idResena && rr.IdUsuario == userId, cancellationToken);
        if (existing is null)
        {
            _db.ResenaReaccion.Add(new ResenaReaccion
            {
                IdResena = idResena,
                IdUsuario = userId,
                TipoReaccion = type,
                FechaReaccion = _clock.UtcNow
            });
        }
        else
        {
            existing.TipoReaccion = type;
            existing.FechaReaccion = _clock.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Reacción '{type}' registrada.");
    }

    public async Task<ServiceResult> AddCommentAsync(
        long userId,
        long idResena,
        string contenido,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contenido))
        {
            return new ServiceResult(false, "El comentario no puede estar vacío.");
        }

        var resena = await _db.Resena
            .Include(r => r.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(r => r.IdResena == idResena, cancellationToken);
        if (resena is null || (resena.Visibilidad == "PRIVADO" && resena.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario != userId))
        {
            return new ServiceResult(false, "Reseña no disponible para comentar.");
        }

        var comentario = new ResenaComentario
        {
            IdResena = idResena,
            IdUsuario = userId,
            ContenidoComentario = contenido.Trim(),
            FechaComentario = _clock.UtcNow
        };
        _db.ResenaComentario.Add(comentario);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Comentario publicado en la reseña.", comentario.IdResenaComentario);
    }

    public async Task<ServiceResult> DeactivateReviewAsync(
        long actorUserId,
        bool canModerateAll,
        long idResena,
        CancellationToken cancellationToken = default)
    {
        var resena = await _db.Resena
            .Include(r => r.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(r => r.IdResena == idResena, cancellationToken);
        if (resena is null)
        {
            return new ServiceResult(false, "Reseña no encontrada.");
        }

        var authorId = resena.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario;
        if (authorId != actorUserId && !canModerateAll)
        {
            return new ServiceResult(false, "No tienes autorización para desactivar esta reseña.");
        }

        _db.Resena.Remove(resena); // AuditSaveChangesInterceptor -> BAJA_LOGICA (estatus = INACTIVO)
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Reseña desactivada (baja lógica INACTIVO).");
    }

    public async Task<ServiceResult> DeactivateCommentAsync(
        long actorUserId,
        bool canModerateAll,
        long idResenaComentario,
        CancellationToken cancellationToken = default)
    {
        var comentario = await _db.ResenaComentario
            .Include(c => c.IdResenaNavigation)
                .ThenInclude(r => r.IdCicloLecturaNavigation)
                    .ThenInclude(cl => cl.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(c => c.IdResenaComentario == idResenaComentario, cancellationToken);
        if (comentario is null)
        {
            return new ServiceResult(false, "Comentario no encontrado.");
        }

        var reviewAuthorId = comentario.IdResenaNavigation.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario;
        if (comentario.IdUsuario != actorUserId && reviewAuthorId != actorUserId && !canModerateAll)
        {
            return new ServiceResult(false, "No tienes autorización para desactivar este comentario.");
        }

        _db.ResenaComentario.Remove(comentario);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Comentario desactivado (baja lógica INACTIVO).");
    }
}
