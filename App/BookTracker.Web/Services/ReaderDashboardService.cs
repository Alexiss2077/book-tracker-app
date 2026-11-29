using BookTracker.Web.Data;
using BookTracker.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

/// <summary>Panel principal del lector (UI-B-01 de AMSI 1.4): lectura actual, racha, semana, metas, nivel y totales.</summary>
public sealed record ReaderDashboardViewModel
{
    public required string NombreUsuario { get; init; }
    public required string Saludo { get; init; }
    public required DateTime FechaLocal { get; init; }
    public ReaderCurrentBook? Lectura { get; init; }
    public int RachaActual { get; init; }
    public int MejorRacha { get; init; }
    public required IReadOnlyList<ReaderWeekDay> Semana { get; init; }
    public int MinutosSemana { get; init; }
    public int MinutosTotales { get; init; }
    public int PaginasTotales { get; init; }
    public decimal VelocidadPromedio { get; init; }
    public int LibrosTerminados { get; init; }
    public int LibrosEnBiblioteca { get; init; }
    public ReaderGoal? Meta { get; init; }
    public int Puntos { get; init; }
    public string? Nivel { get; init; }
    public int? NumeroNivel { get; init; }
    public int? PuntosSiguienteNivel { get; init; }
    public ReaderQuote? UltimaCita { get; init; }
}

public sealed record ReaderCurrentBook(
    long IdLibro, long IdEjemplarUsuario, string Titulo, string? Autor, string? UrlPortada,
    int PaginaActual, int TotalPaginas, decimal Porcentaje, bool EnCurso, DateTime? UltimaSesionLocal, IReadOnlyList<string> Generos,
    bool SinIniciar = false);

public sealed record ReaderWeekDay(string Etiqueta, DateOnly Fecha, int Minutos, bool EsHoy, bool EsFuturo);

public sealed record ReaderGoal(string Titulo, int Objetivo, int Avance, decimal Porcentaje, string Unidad, DateOnly FechaFin);

public sealed record ReaderQuote(string Texto, int? Pagina, string Libro);

public interface IReaderDashboardService
{
    Task<ReaderDashboardViewModel> GetAsync(long userId, string userName, CancellationToken ct = default);
}

public sealed class ReaderDashboardService : IReaderDashboardService
{
    private static readonly string[] DayLabels = ["L", "M", "X", "J", "V", "S", "D"];
    private static readonly HashSet<string> NegativeMovements = new(StringComparer.OrdinalIgnoreCase) { "CANJE", "PENALIZACION", "DEDUCCION", "CARGO" };

    private readonly BookTrackerContext _db;

    public ReaderDashboardService(BookTrackerContext db) => _db = db;

    public async Task<ReaderDashboardViewModel> GetAsync(long userId, string userName, CancellationToken ct = default)
    {
        var nowLocal = MexicoTime.ToLocal(DateTime.UtcNow);
        var today = DateOnly.FromDateTime(nowLocal);
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

        // Sesiones del usuario (consulta liviana; el filtro global ya excluye bajas lógicas)
        var sessions = await _db.SesionLectura.AsNoTracking()
            .Where(s => s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .Select(s => new { s.IdCicloLectura, s.FechaInicio, s.PaginaInicio, s.PaginaFin, s.MinutosNetos, s.PaginasPorMinuto })
            .ToListAsync(ct);

        var byDay = sessions
            .GroupBy(s => DateOnly.FromDateTime(MexicoTime.ToLocal(s.FechaInicio)))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.MinutosNetos));
        var week = Enumerable.Range(0, 7)
            .Select(i => monday.AddDays(i))
            .Select((d, i) => new ReaderWeekDay(DayLabels[i], d, byDay.GetValueOrDefault(d), d == today, d > today))
            .ToList();

        var cycles = await _db.CicloLectura.AsNoTracking()
            .Where(c => c.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .Select(c => new
            {
                c.IdCicloLectura,
                c.IdEjemplarUsuario,
                c.EstadoCiclo,
                c.FechaInicio,
                Pagina = c.ProgresoLectura.OrderByDescending(p => p.FechaRegistro).Select(p => (int?)p.PaginaActual).FirstOrDefault(),
                c.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibro,
                Titulo = c.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal,
                c.IdEjemplarUsuarioNavigation.IdEdicionNavigation.NumeroPaginas,
                c.IdEjemplarUsuarioNavigation.IdEdicionNavigation.UrlPortada,
                Autor = c.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.LibroAutor
                    .OrderBy(a => a.OrdenCredito)
                    .Select(a => a.IdAutorNavigation.Nombre + " " + a.IdAutorNavigation.ApellidoPaterno)
                    .FirstOrDefault(),
                Generos = c.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.LibroGenero
                    .Select(g => g.IdGeneroNavigation.NombreGenero).Take(2).ToList()
            })
            .ToListAsync(ct);

        var lastSessionByCycle = sessions.GroupBy(s => s.IdCicloLectura).ToDictionary(g => g.Key, g => g.Max(x => x.FechaInicio));
        // Lectura actual: ciclo en curso más reciente; si no hay, la última lectura registrada
        var current = cycles
            .OrderByDescending(c => c.EstadoCiclo == "EN_CURSO")
            .ThenByDescending(c => lastSessionByCycle.TryGetValue(c.IdCicloLectura, out var last) ? last : c.FechaInicio.ToDateTime(TimeOnly.MinValue))
            .FirstOrDefault();

        // Libro marcado como "Leyendo actualmente" / "En relectura" en la biblioteca y sin ciclo en curso:
        // tiene prioridad sobre una lectura ya terminada (aún no tiene sesiones con el cronómetro)
        var enCursoIds = cycles.Where(c => c.EstadoCiclo == "EN_CURSO").Select(c => c.IdEjemplarUsuario).ToHashSet();
        var marcado = current is { EstadoCiclo: "EN_CURSO" }
            ? null
            : await _db.EjemplarUsuario.AsNoTracking()
                .Where(e => e.IdUsuario == userId &&
                            (e.IdEstadoLecturaNavigation.CodigoEstado == "LEYENDO" || e.IdEstadoLecturaNavigation.CodigoEstado == "RELEYENDO"))
                .OrderByDescending(e => e.FechaModificacion ?? e.FechaCreacion)
                .Select(e => new
                {
                    e.IdEjemplarUsuario,
                    e.IdEdicionNavigation.IdLibro,
                    Titulo = e.IdEdicionNavigation.IdLibroNavigation.TituloOriginal,
                    e.IdEdicionNavigation.NumeroPaginas,
                    e.IdEdicionNavigation.UrlPortada,
                    Autor = e.IdEdicionNavigation.IdLibroNavigation.LibroAutor
                        .OrderBy(a => a.OrdenCredito)
                        .Select(a => a.IdAutorNavigation.Nombre + " " + a.IdAutorNavigation.ApellidoPaterno)
                        .FirstOrDefault(),
                    Generos = e.IdEdicionNavigation.IdLibroNavigation.LibroGenero
                        .Select(g => g.IdGeneroNavigation.NombreGenero).Take(2).ToList()
                })
                .FirstOrDefaultAsync(ct);

        ReaderCurrentBook? lectura = null;
        if (marcado is not null && !enCursoIds.Contains(marcado.IdEjemplarUsuario))
        {
            lectura = new ReaderCurrentBook(
                marcado.IdLibro, marcado.IdEjemplarUsuario, marcado.Titulo, marcado.Autor, marcado.UrlPortada,
                0, Math.Max(1, marcado.NumeroPaginas), 0m, true, null, marcado.Generos, SinIniciar: true);
        }
        else if (current is not null)
        {
            var enCurso = current.EstadoCiclo == "EN_CURSO";
            var pagina = current.Pagina ?? sessions.Where(s => s.IdCicloLectura == current.IdCicloLectura).Select(s => (int?)s.PaginaFin).Max() ?? 0;
            if (!enCurso)
            {
                pagina = current.NumeroPaginas;
            }

            var total = Math.Max(1, current.NumeroPaginas);
            lectura = new ReaderCurrentBook(
                current.IdLibro, current.IdEjemplarUsuario, current.Titulo, current.Autor, current.UrlPortada,
                Math.Min(pagina, total), total, Math.Round(Math.Min(100m, pagina * 100m / total), 1), enCurso,
                lastSessionByCycle.TryGetValue(current.IdCicloLectura, out var lastUtc) ? MexicoTime.ToLocal(lastUtc) : null,
                current.Generos);
        }

        var rachas = await _db.RachaLectura.AsNoTracking()
            .Where(r => r.IdHabitoLecturaNavigation.IdUsuario == userId)
            .Select(r => new { r.DiasConsecutivos, r.EsRachaActual })
            .ToListAsync(ct);

        var meta = await _db.MetaLectura.AsNoTracking()
            .Where(m => m.IdUsuario == userId && m.EstadoMeta == "EN_PROGRESO")
            .OrderBy(m => m.FechaFin)
            .Select(m => new
            {
                m.TituloMeta,
                m.ValorObjetivo,
                m.FechaFin,
                Unidad = m.IdTipoMetaNavigation.UnidadMedida,
                Ultimo = m.ProgresoMeta.OrderByDescending(p => p.FechaCorte).Select(p => new { p.ValorAcumulado, p.PorcentajeCumplimiento }).FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

        var movimientos = await _db.MovimientoPuntos.AsNoTracking()
            .Where(m => m.IdUsuario == userId)
            .Select(m => new { m.TipoMovimiento, m.CantidadPuntos })
            .ToListAsync(ct);
        var puntos = movimientos.Sum(m => NegativeMovements.Contains(m.TipoMovimiento) ? -Math.Abs(m.CantidadPuntos) : m.CantidadPuntos);
        var niveles = await _db.NivelLector.AsNoTracking().OrderBy(n => n.PuntosMinimos).ToListAsync(ct);
        var nivel = niveles.LastOrDefault(n => puntos >= n.PuntosMinimos);
        var siguiente = niveles.FirstOrDefault(n => n.PuntosMinimos > puntos);

        var cita = await _db.Cita.AsNoTracking()
            .Where(c => c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .OrderByDescending(c => c.EsFavorita).ThenByDescending(c => c.FechaCreacion)
            .Select(c => new ReaderQuote(c.TextoCita, c.NumeroPagina, c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal))
            .FirstOrDefaultAsync(ct);

        var librosEnBiblioteca = await _db.EjemplarUsuario.AsNoTracking().CountAsync(e => e.IdUsuario == userId, ct);

        var saludo = nowLocal.Hour switch
        {
            < 12 => "Buenos días",
            < 19 => "Buenas tardes",
            _ => "Buenas noches"
        };

        return new ReaderDashboardViewModel
        {
            NombreUsuario = userName,
            Saludo = saludo,
            FechaLocal = nowLocal,
            Lectura = lectura,
            RachaActual = rachas.Where(r => r.EsRachaActual).Select(r => r.DiasConsecutivos).DefaultIfEmpty(0).Max(),
            MejorRacha = rachas.Select(r => r.DiasConsecutivos).DefaultIfEmpty(0).Max(),
            Semana = week,
            MinutosSemana = week.Sum(d => d.Minutos),
            MinutosTotales = sessions.Sum(s => s.MinutosNetos),
            PaginasTotales = sessions.Sum(s => Math.Max(0, s.PaginaFin - s.PaginaInicio)),
            VelocidadPromedio = sessions.Count == 0 ? 0 : Math.Round(sessions.Average(s => s.PaginasPorMinuto), 2),
            LibrosTerminados = cycles.Count(c => c.EstadoCiclo == "COMPLETADO"),
            LibrosEnBiblioteca = librosEnBiblioteca,
            Meta = meta is null ? null : new ReaderGoal(
                meta.TituloMeta, meta.ValorObjetivo, meta.Ultimo?.ValorAcumulado ?? 0,
                Math.Min(100m, meta.Ultimo?.PorcentajeCumplimiento ?? 0m), meta.Unidad, meta.FechaFin),
            Puntos = puntos,
            Nivel = nivel?.NombreNivel,
            NumeroNivel = nivel?.NumeroNivel,
            PuntosSiguienteNivel = siguiente?.PuntosMinimos,
            UltimaCita = cita
        };
    }
}
