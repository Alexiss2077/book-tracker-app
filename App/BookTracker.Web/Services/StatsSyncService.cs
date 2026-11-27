using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Community;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public interface IStatsSyncService
{
    Task<StatsAndSyncDashboardViewModel> GetDashboardAsync(long userId, bool includeAlgebraQueries = true, CancellationToken cancellationToken = default);
    Task<ServiceResult> ConsolidateStatsAsync(long userId, CancellationToken cancellationToken = default);
    Task<(byte[] Bytes, string ContentType, string FileName)?> GenerateReportFileAsync(long userId, string formato, CancellationToken cancellationToken = default);
    Task<ServiceResult> SyncDeviceAsync(long userId, long idDispositivoUsuario, string tipoSincronizacion, CancellationToken cancellationToken = default);
    Task<RelationalAlgebraReportViewModel> ExecuteAll10RelationalAlgebraQueriesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Q1ActiveUserDto>> ExecuteQ1Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q2PopularBookDto>> ExecuteQ2Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q3UserInvestmentDto>> ExecuteQ3Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q4PendingPrivacyConsentDto>> ExecuteQ4Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q5ReadingSpeedAboveGlobalDto>> ExecuteQ5Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q6TopRatedBooksDto>> ExecuteQ6Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q7ActiveStreakGamifiedDto>> ExecuteQ7Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q8ClubActivityDto>> ExecuteQ8Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q9AuditSecurityTimelineDto>> ExecuteQ9Async(CancellationToken ct = default);
    Task<IReadOnlyList<Q10MultiFormatCompletedReaderDto>> ExecuteQ10Async(CancellationToken ct = default);
}

public sealed class StatsSyncService : IStatsSyncService
{
    private readonly BookTrackerContext _db;
    private readonly IClock _clock;
    private readonly IWebHostEnvironment _env;

    public StatsSyncService(BookTrackerContext db, IClock clock, IWebHostEnvironment env)
    {
        _db = db;
        _clock = clock;
        _env = env;
    }

    public async Task<StatsAndSyncDashboardViewModel> GetDashboardAsync(
        long userId,
        bool includeAlgebraQueries = true,
        CancellationToken cancellationToken = default)
    {
        var sesiones = await _db.SesionLectura
            .AsNoTracking()
            .Where(s => s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .Select(s => new { s.MinutosNetos, Paginas = s.PaginaFin - s.PaginaInicio })
            .ToListAsync(cancellationToken);

        var diarias = await _db.EstadisticaDiaria
            .AsNoTracking()
            .Where(d => d.IdUsuario == userId)
            .OrderByDescending(d => d.FechaEstadistica)
            .Take(14)
            .Select(d => new DailyStatRowViewModel
            {
                Fecha = d.FechaEstadistica,
                MinutosLeidos = d.MinutosLeidos,
                PaginasLeidas = d.PaginasLeidas,
                SesionesCompletadas = d.SesionesCompletadas
            })
            .ToListAsync(cancellationToken);

        var mensuales = await _db.EstadisticaMensual
            .AsNoTracking()
            .Include(m => m.IdNivelLectorNavigation)
            .Where(m => m.IdUsuario == userId)
            .OrderByDescending(m => m.Anio)
            .ThenByDescending(m => m.Mes)
            .Take(12)
            .Select(m => new MonthlyStatRowViewModel
            {
                Anio = m.Anio,
                Mes = m.Mes,
                Nivel = m.IdNivelLectorNavigation.NombreNivel,
                TotalMinutos = m.TotalMinutos,
                TotalPaginas = m.TotalPaginas,
                LibrosTerminados = m.LibrosTerminados
            })
            .ToListAsync(cancellationToken);

        var reportes = await _db.ReporteGenerado
            .AsNoTracking()
            .Where(r => r.IdUsuario == userId)
            .OrderByDescending(r => r.FechaGeneracion)
            .Take(15)
            .Select(r => new GeneratedReportRowViewModel
            {
                IdReporteGenerado = r.IdReporteGenerado,
                TipoReporte = r.TipoReporte,
                FormatoExportacion = r.FormatoExportacion,
                FechaGeneracion = r.FechaGeneracion,
                Descripcion = r.Descripcion
            })
            .ToListAsync(cancellationToken);

        var dispositivosRaw = await _db.DispositivoUsuario
            .AsNoTracking()
            .Include(d => d.SincronizacionDispositivo)
            .Where(d => d.IdUsuario == userId)
            .OrderByDescending(d => d.UltimoAcceso)
            .ToListAsync(cancellationToken);

        var dispositivos = dispositivosRaw.Select(d =>
        {
            var lastSync = d.SincronizacionDispositivo.OrderByDescending(s => s.FechaSincronizacion).FirstOrDefault();
            return new SyncDeviceRowViewModel
            {
                IdDispositivoUsuario = d.IdDispositivoUsuario,
                NombreDispositivo = d.NombreDispositivo,
                SistemaOperativo = d.SistemaOperativo,
                UltimaSincronizacion = lastSync?.FechaSincronizacion,
                UltimosRegistros = lastSync?.RegistrosSincronizados ?? 0,
                UltimoResultado = lastSync?.ResultadoSync
            };
        }).ToList();

        var exportaciones = await _db.ExportacionDatos
            .AsNoTracking()
            .Where(e => e.IdUsuario == userId)
            .OrderByDescending(e => e.FechaSolicitud)
            .Take(15)
            .Select(e => new DataExportRowViewModel
            {
                IdExportacionDatos = e.IdExportacionDatos,
                FormatoArchivo = e.FormatoArchivo,
                EstadoExportacion = e.EstadoExportacion,
                HashSha256 = e.HashSha256,
                FechaSolicitud = e.FechaSolicitud
            })
            .ToListAsync(cancellationToken);

        return new StatsAndSyncDashboardViewModel
        {
            TotalMinutos = sesiones.Sum(s => s.MinutosNetos),
            TotalPaginas = sesiones.Sum(s => s.Paginas),
            TotalSesiones = sesiones.Count,
            EstadisticasDiarias = diarias,
            EstadisticasMensuales = mensuales,
            ReportesGenerados = reportes,
            Dispositivos = dispositivos,
            Exportaciones = exportaciones,
            ConsultasAR = includeAlgebraQueries
                ? await ExecuteAll10RelationalAlgebraQueriesAsync(cancellationToken)
                : new RelationalAlgebraReportViewModel()
        };
    }

    public async Task<ServiceResult> ConsolidateStatsAsync(long userId, CancellationToken cancellationToken = default)
    {
        var utcNow = _clock.UtcNow;
        var today = DateOnly.FromDateTime(utcNow);

        var sesiones = await _db.SesionLectura
            .AsNoTracking()
            .Where(s => s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId)
            .Select(s => new { s.FechaInicio, s.MinutosNetos, Paginas = s.PaginaFin - s.PaginaInicio })
            .ToListAsync(cancellationToken);

        var todaySessions = sesiones.Where(s => DateOnly.FromDateTime(s.FechaInicio) == today).ToList();
        var dailyMins = todaySessions.Sum(s => s.MinutosNetos);
        var dailyPages = todaySessions.Sum(s => s.Paginas);

        var dailyRow = await _db.EstadisticaDiaria
            .FirstOrDefaultAsync(d => d.IdUsuario == userId && d.FechaEstadistica == today, cancellationToken);
        if (dailyRow is null)
        {
            _db.EstadisticaDiaria.Add(new EstadisticaDiaria
            {
                IdUsuario = userId,
                FechaEstadistica = today,
                MinutosLeidos = dailyMins,
                PaginasLeidas = dailyPages,
                SesionesCompletadas = todaySessions.Count,
                Descripcion = "Consolidación B7"
            });
        }
        else
        {
            dailyRow.MinutosLeidos = dailyMins;
            dailyRow.PaginasLeidas = dailyPages;
            dailyRow.SesionesCompletadas = todaySessions.Count;
        }

        var monthSessions = sesiones.Where(s => s.FechaInicio.Year == utcNow.Year && s.FechaInicio.Month == utcNow.Month).ToList();
        var finishedThisMonth = await _db.CicloLectura
            .CountAsync(c => c.IdEjemplarUsuarioNavigation.IdUsuario == userId &&
                             c.EstadoCiclo == "COMPLETADO" &&
                             c.FechaFin.HasValue &&
                             c.FechaFin.Value.Year == utcNow.Year &&
                             c.FechaFin.Value.Month == utcNow.Month, cancellationToken);

        var puntos = await _db.MovimientoPuntos
            .Where(mp => mp.IdUsuario == userId)
            .SumAsync(mp => (int?)mp.CantidadPuntos, cancellationToken) ?? 0;

        var nivel = await _db.NivelLector
            .Where(n => puntos >= n.PuntosMinimos && puntos <= n.PuntosMaximos)
            .FirstOrDefaultAsync(cancellationToken)
            ?? await _db.NivelLector.OrderBy(n => n.NumeroNivel).FirstAsync(cancellationToken);

        var monthlyRow = await _db.EstadisticaMensual
            .FirstOrDefaultAsync(m => m.IdUsuario == userId && m.Anio == utcNow.Year && m.Mes == utcNow.Month, cancellationToken);
        if (monthlyRow is null)
        {
            _db.EstadisticaMensual.Add(new EstadisticaMensual
            {
                IdUsuario = userId,
                IdNivelLector = nivel.IdNivelLector,
                Anio = utcNow.Year,
                Mes = utcNow.Month,
                TotalMinutos = monthSessions.Sum(s => s.MinutosNetos),
                TotalPaginas = monthSessions.Sum(s => s.Paginas),
                LibrosTerminados = finishedThisMonth,
                Descripcion = "Consolidación mensual B7"
            });
        }
        else
        {
            monthlyRow.IdNivelLector = nivel.IdNivelLector;
            monthlyRow.TotalMinutos = monthSessions.Sum(s => s.MinutosNetos);
            monthlyRow.TotalPaginas = monthSessions.Sum(s => s.Paginas);
            monthlyRow.LibrosTerminados = finishedThisMonth;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Estadísticas consolidadas ({utcNow:yyyy-MM}): {monthSessions.Sum(s => s.MinutosNetos)} min, {monthSessions.Sum(s => s.Paginas)} págs.");
    }

    public async Task<(byte[] Bytes, string ContentType, string FileName)?> GenerateReportFileAsync(
        long userId,
        string formato,
        CancellationToken cancellationToken = default)
    {
        var fmt = string.Equals(formato, "CSV", StringComparison.OrdinalIgnoreCase) ? "CSV" : "JSON";
        var dash = await GetDashboardAsync(userId, includeAlgebraQueries: false, cancellationToken);
        var utcNow = _clock.UtcNow;

        byte[] bytes;
        string contentType;
        string ext;
        if (fmt == "CSV")
        {
            var sb = new StringBuilder();
            sb.AppendLine("Anio,Mes,Nivel,TotalMinutos,TotalPaginas,LibrosTerminados");
            foreach (var m in dash.EstadisticasMensuales)
            {
                sb.AppendLine($"{m.Anio},{m.Mes},\"{m.Nivel}\",{m.TotalMinutos},{m.TotalPaginas},{m.LibrosTerminados}");
            }
            bytes = Encoding.UTF8.GetBytes(sb.ToString());
            contentType = "text/csv; charset=utf-8";
            ext = "csv";
        }
        else
        {
            var json = JsonSerializer.Serialize(new
            {
                GeneradoUtc = utcNow,
                dash.TotalMinutos,
                dash.TotalPaginas,
                dash.TotalSesiones,
                dash.EstadisticasDiarias,
                dash.EstadisticasMensuales
            }, new JsonSerializerOptions { WriteIndented = true });
            bytes = Encoding.UTF8.GetBytes(json);
            contentType = "application/json; charset=utf-8";
            ext = "json";
        }

        var dir = Path.Combine(_env.ContentRootPath, "App_Data", "Reports");
        Directory.CreateDirectory(dir);
        var fileName = $"reporte_lectura_u{userId}_{utcNow:yyyyMMddHHmmss}.{ext}";
        var fullPath = Path.Combine(dir, fileName);
        await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken);

        _db.ReporteGenerado.Add(new ReporteGenerado
        {
            IdUsuario = userId,
            TipoReporte = "RESUMEN_MENSUAL",
            FormatoExportacion = fmt,
            RutaArchivo = fullPath,
            FechaGeneracion = utcNow,
            Descripcion = $"Reporte B7 generado ({fmt}, {bytes.Length} bytes)"
        });
        await _db.SaveChangesAsync(cancellationToken);

        return (bytes, contentType, fileName);
    }

    public async Task<ServiceResult> SyncDeviceAsync(
        long userId,
        long idDispositivoUsuario,
        string tipoSincronizacion,
        CancellationToken cancellationToken = default)
    {
        var disp = await _db.DispositivoUsuario
            .FirstOrDefaultAsync(d => d.IdDispositivoUsuario == idDispositivoUsuario && d.IdUsuario == userId, cancellationToken);
        if (disp is null)
        {
            return new ServiceResult(false, "Dispositivo no encontrado.");
        }

        var utcNow = _clock.UtcNow;
        var itemCount = await _db.EjemplarUsuario.CountAsync(e => e.IdUsuario == userId, cancellationToken)
                      + await _db.SesionLectura.CountAsync(s => s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId, cancellationToken);

        disp.UltimoAcceso = utcNow;
        var sync = new SincronizacionDispositivo
        {
            IdDispositivoUsuario = disp.IdDispositivoUsuario,
            TipoSincronizacion = string.IsNullOrWhiteSpace(tipoSincronizacion) ? "INCREMENTAL" : tipoSincronizacion.Trim().ToUpperInvariant(),
            RegistrosSincronizados = itemCount,
            ResultadoSync = "EXITOSO",
            FechaSincronizacion = utcNow,
            Descripcion = "Sincronización B9 última edición resuelta"
        };
        _db.SincronizacionDispositivo.Add(sync);
        await _db.SaveChangesAsync(cancellationToken);

        return new ServiceResult(true, $"Dispositivo '{disp.NombreDispositivo}' sincronizado ({itemCount} registros).", sync.IdSincronizacionDispositivo);
    }

    public async Task<RelationalAlgebraReportViewModel> ExecuteAll10RelationalAlgebraQueriesAsync(CancellationToken cancellationToken = default) =>
        new()
        {
            Q1 = await ExecuteQ1Async(cancellationToken),
            Q2 = await ExecuteQ2Async(cancellationToken),
            Q3 = await ExecuteQ3Async(cancellationToken),
            Q4 = await ExecuteQ4Async(cancellationToken),
            Q5 = await ExecuteQ5Async(cancellationToken),
            Q6 = await ExecuteQ6Async(cancellationToken),
            Q7 = await ExecuteQ7Async(cancellationToken),
            Q8 = await ExecuteQ8Async(cancellationToken),
            Q9 = await ExecuteQ9Async(cancellationToken),
            Q10 = await ExecuteQ10Async(cancellationToken)
        };

    // Q1 [A1-A3]: Usuarios activos con correo confirmado, perfil, rol vigente y metadatos criptográficos
    public async Task<IReadOnlyList<Q1ActiveUserDto>> ExecuteQ1Async(CancellationToken ct = default) =>
        await (from u in _db.Usuario.AsNoTracking()
               join p in _db.PerfilUsuario.AsNoTracking() on u.IdUsuario equals p.IdUsuario
               join ur in _db.UsuarioRol.AsNoTracking() on u.IdUsuario equals ur.IdUsuario
               join r in _db.Rol.AsNoTracking() on ur.IdRol equals r.IdRol
               join c in _db.CredencialUsuario.AsNoTracking() on u.IdUsuario equals c.IdUsuario
               where u.CorreoConfirmado
               orderby r.NivelJerarquia, u.IdUsuario
               select new Q1ActiveUserDto(
                   u.IdUsuario,
                   u.NombreUsuario,
                   p.Nombre + " " + p.ApellidoPaterno,
                   p.Pais ?? string.Empty,
                   r.CodigoRol,
                   r.NivelJerarquia,
                   c.AlgoritmoHash,
                   c.CostoHash,
                   c.RequiereCambio))
            .ToListAsync(ct);

    // Q2 [A6-A7]: Libros con autor principal (orden_credito=1), editorial, formato y >= 2 lectores únicos
    public async Task<IReadOnlyList<Q2PopularBookDto>> ExecuteQ2Async(CancellationToken ct = default)
    {
        var flat = await (from l in _db.Libro.AsNoTracking()
                          join la in _db.LibroAutor.AsNoTracking() on l.IdLibro equals la.IdLibro
                          join a in _db.Autor.AsNoTracking() on la.IdAutor equals a.IdAutor
                          join e in _db.Edicion.AsNoTracking() on l.IdLibro equals e.IdLibro
                          join ed in _db.Editorial.AsNoTracking() on e.IdEditorial equals ed.IdEditorial
                          join f in _db.FormatoLibro.AsNoTracking() on e.IdFormatoLibro equals f.IdFormatoLibro
                          join eu in _db.EjemplarUsuario.AsNoTracking() on e.IdEdicion equals eu.IdEdicion
                          where la.OrdenCredito == 1
                          select new
                          {
                              l.IdLibro,
                              l.TituloOriginal,
                              a.Nombre,
                              a.ApellidoPaterno,
                              ed.NombreEditorial,
                              f.NombreFormato,
                              eu.IdUsuario,
                              eu.IdEjemplarUsuario
                          })
            .ToListAsync(ct);

        return flat
            .GroupBy(x => new { x.IdLibro, x.TituloOriginal, x.Nombre, x.ApellidoPaterno, x.NombreEditorial, x.NombreFormato })
            .Select(g => new Q2PopularBookDto(
                g.Key.IdLibro,
                g.Key.TituloOriginal,
                $"{g.Key.Nombre} {g.Key.ApellidoPaterno}",
                g.Key.NombreEditorial,
                g.Key.NombreFormato,
                g.Select(x => x.IdUsuario).Distinct().Count(),
                g.Select(x => x.IdEjemplarUsuario).Distinct().Count()))
            .Where(r => r.TotalLectoresUnicos >= 2)
            .OrderByDescending(r => r.TotalLectoresUnicos)
            .ThenBy(r => r.TituloOriginal, StringComparer.Ordinal)
            .ToList();
    }

    // Q3 [A7-A8]: Inversión total por usuario y moneda combinando copias físicas y archivos digitales (LEFT JOIN)
    public async Task<IReadOnlyList<Q3UserInvestmentDto>> ExecuteQ3Async(CancellationToken ct = default)
    {
        var flat = await (from u in _db.Usuario.AsNoTracking()
                          join eu in _db.EjemplarUsuario.AsNoTracking() on u.IdUsuario equals eu.IdUsuario
                          join adq in _db.Adquisicion.AsNoTracking() on eu.IdEjemplarUsuario equals adq.IdEjemplarUsuario
                          join cf in _db.CopiaFisica.AsNoTracking() on eu.IdEjemplarUsuario equals cf.IdEjemplarUsuario into cfGrp
                          from cf in cfGrp.DefaultIfEmpty()
                          join ad in _db.ArchivoDigital.AsNoTracking() on eu.IdEjemplarUsuario equals ad.IdEjemplarUsuario into adGrp
                          from ad in adGrp.DefaultIfEmpty()
                          select new
                          {
                              u.IdUsuario,
                              u.NombreUsuario,
                              adq.Moneda,
                              Precio = adq.PrecioPagado ?? 0m,
                              IdCopiaFisica = (long?)cf.IdCopiaFisica,
                              IdArchivoDigital = (long?)ad.IdArchivoDigital
                          })
            .ToListAsync(ct);

        return flat
            .GroupBy(x => new { x.IdUsuario, x.NombreUsuario, x.Moneda })
            .Select(g => new Q3UserInvestmentDto(
                g.Key.IdUsuario,
                g.Key.NombreUsuario,
                g.Key.Moneda,
                g.Where(x => x.IdCopiaFisica.HasValue).Select(x => x.IdCopiaFisica!.Value).Distinct().Count(),
                g.Where(x => x.IdArchivoDigital.HasValue).Select(x => x.IdArchivoDigital!.Value).Distinct().Count(),
                g.Sum(x => x.Precio)))
            .Where(r => r.InversionTotal > 0m)
            .OrderByDescending(r => r.InversionTotal)
            .ToList();
    }

    // Q4 [A1+A5]: Diferencia de conjuntos (EXCEPT) — Usuarios activos pendientes de aceptar Aviso vigente
    public async Task<IReadOnlyList<Q4PendingPrivacyConsentDto>> ExecuteQ4Async(CancellationToken ct = default)
    {
        var activos = _db.Usuario.AsNoTracking();

        var aceptaron = from u in _db.Usuario.AsNoTracking()
                        join cp in _db.ConsentimientoPrivacidad.AsNoTracking() on u.IdUsuario equals cp.IdUsuario
                        join vap in _db.VersionAvisoPrivacidad.AsNoTracking() on cp.IdVersionAvisoPrivacidad equals vap.IdVersionAvisoPrivacidad
                        where vap.EsVigente
                        select u;

        return await activos
            .Except(aceptaron)
            .OrderBy(u => u.IdUsuario)
            .Select(u => new Q4PendingPrivacyConsentDto(u.IdUsuario, u.NombreUsuario, u.Correo))
            .ToListAsync(ct);
    }

    // Q5 [A6+A7+B1]: Velocidad lectora (PPM) y minutos por usuario y género por encima del promedio global
    public async Task<IReadOnlyList<Q5ReadingSpeedAboveGlobalDto>> ExecuteQ5Async(CancellationToken ct = default)
    {
        var globalAvg = await _db.SesionLectura.AsNoTracking()
            .Select(s => (decimal?)s.PaginasPorMinuto)
            .AverageAsync(ct) ?? 0m;

        var grouped = await (from u in _db.Usuario.AsNoTracking()
                             join eu in _db.EjemplarUsuario.AsNoTracking() on u.IdUsuario equals eu.IdUsuario
                             join e in _db.Edicion.AsNoTracking() on eu.IdEdicion equals e.IdEdicion
                             join lg in _db.LibroGenero.AsNoTracking() on e.IdLibro equals lg.IdLibro
                             join g in _db.Genero.AsNoTracking() on lg.IdGenero equals g.IdGenero
                             join cl in _db.CicloLectura.AsNoTracking() on eu.IdEjemplarUsuario equals cl.IdEjemplarUsuario
                             join sl in _db.SesionLectura.AsNoTracking() on cl.IdCicloLectura equals sl.IdCicloLectura
                             group sl by new { u.IdUsuario, u.NombreUsuario, g.NombreGenero } into grp
                             where grp.Average(x => x.PaginasPorMinuto) > globalAvg
                             select new
                             {
                                 grp.Key.IdUsuario,
                                 grp.Key.NombreUsuario,
                                 grp.Key.NombreGenero,
                                 MinutosTotales = grp.Sum(x => x.MinutosNetos),
                                 PromedioPpm = grp.Average(x => x.PaginasPorMinuto)
                             })
            .ToListAsync(ct);

        return grouped
            .Select(x => new Q5ReadingSpeedAboveGlobalDto(
                x.IdUsuario,
                x.NombreUsuario,
                x.NombreGenero,
                x.MinutosTotales,
                Math.Round(x.PromedioPpm, 2, MidpointRounding.AwayFromZero)))
            .OrderByDescending(x => x.PromedioPpm)
            .ToList();
    }

    // Q6 [B1-B3]: Ranking de libros evaluados con puntaje global, criterios, reseñas sin spoilers y reacciones
    public async Task<IReadOnlyList<Q6TopRatedBooksDto>> ExecuteQ6Async(CancellationToken ct = default)
    {
        var flat = await (from l in _db.Libro.AsNoTracking()
                          join e in _db.Edicion.AsNoTracking() on l.IdLibro equals e.IdLibro
                          join eu in _db.EjemplarUsuario.AsNoTracking() on e.IdEdicion equals eu.IdEdicion
                          join cl in _db.CicloLectura.AsNoTracking() on eu.IdEjemplarUsuario equals cl.IdEjemplarUsuario
                          join cal in _db.Calificacion.AsNoTracking() on cl.IdCicloLectura equals cal.IdCicloLectura
                          join cc in _db.CalificacionCriterio.AsNoTracking() on cal.IdCalificacion equals cc.IdCalificacion into ccGrp
                          from cc in ccGrp.DefaultIfEmpty()
                          join r in _db.Resena.AsNoTracking() on cl.IdCicloLectura equals r.IdCicloLectura into rGrp
                          from r in rGrp.DefaultIfEmpty()
                          join rr in _db.ResenaReaccion.AsNoTracking() on r.IdResena equals rr.IdResena into rrGrp
                          from rr in rrGrp.DefaultIfEmpty()
                          select new
                          {
                              l.IdLibro,
                              l.TituloOriginal,
                              cal.IdCalificacion,
                              cal.PuntajeGlobal,
                              PuntajeCriterio = (decimal?)cc.PuntajeCriterio,
                              IdResena = (long?)r.IdResena,
                              ContieneSpoilers = (bool?)r.ContieneSpoilers,
                              Visibilidad = r != null ? r.Visibilidad : null,
                              IdReaccion = (long?)rr.IdResenaReaccion
                          })
            .ToListAsync(ct);

        return flat
            .GroupBy(x => new { x.IdLibro, x.TituloOriginal })
            .Where(g => g.Select(x => x.IdCalificacion).Distinct().Any())
            .Select(g =>
            {
                var critScores = g.Where(x => x.PuntajeCriterio.HasValue).Select(x => x.PuntajeCriterio!.Value).ToList();
                return new Q6TopRatedBooksDto(
                    g.Key.IdLibro,
                    g.Key.TituloOriginal,
                    Math.Round(g.Average(x => x.PuntajeGlobal), 2, MidpointRounding.AwayFromZero),
                    critScores.Count > 0 ? Math.Round(critScores.Average(), 2, MidpointRounding.AwayFromZero) : null,
                    g.Where(x => x.IdResena.HasValue && x.ContieneSpoilers == false && x.Visibilidad == "PUBLICO")
                        .Select(x => x.IdResena!.Value).Distinct().Count(),
                    g.Where(x => x.IdReaccion.HasValue).Select(x => x.IdReaccion!.Value).Distinct().Count());
            })
            .OrderByDescending(x => x.PuntajeGlobalPromedio)
            .ThenByDescending(x => x.TotalReacciones)
            .ToList();
    }

    // Q7 [B4-B6]: Lectores con racha activa, nivel lector, puntos acumulados >= puntos_minimos y >= 2 logros
    public async Task<IReadOnlyList<Q7ActiveStreakGamifiedDto>> ExecuteQ7Async(CancellationToken ct = default)
    {
        var flat = await (from u in _db.Usuario.AsNoTracking()
                          join hl in _db.HabitoLectura.AsNoTracking() on u.IdUsuario equals hl.IdUsuario
                          join rl in _db.RachaLectura.AsNoTracking() on hl.IdHabitoLectura equals rl.IdHabitoLectura
                          join em in _db.EstadisticaMensual.AsNoTracking() on u.IdUsuario equals em.IdUsuario
                          join nl in _db.NivelLector.AsNoTracking() on em.IdNivelLector equals nl.IdNivelLector
                          join lu in _db.LogroUsuario.AsNoTracking() on u.IdUsuario equals lu.IdUsuario
                          where hl.ActivoHabito && rl.EsRachaActual
                          let pts = _db.MovimientoPuntos
                              .Where(mp => mp.IdUsuario == u.IdUsuario)
                              .Sum(mp => (int?)mp.CantidadPuntos) ?? 0
                          where pts >= nl.PuntosMinimos
                          select new
                          {
                              u.IdUsuario,
                              u.NombreUsuario,
                              nl.NombreNivel,
                              nl.PuntosMinimos,
                              rl.DiasConsecutivos,
                              lu.IdLogro,
                              PuntosAcumulados = pts
                          })
            .ToListAsync(ct);

        return flat
            .GroupBy(x => new { x.IdUsuario, x.NombreUsuario, x.NombreNivel, x.PuntosMinimos, x.PuntosAcumulados })
            .Select(g => new Q7ActiveStreakGamifiedDto(
                g.Key.IdUsuario,
                g.Key.NombreUsuario,
                g.Key.NombreNivel,
                g.Max(x => x.DiasConsecutivos),
                g.Select(x => x.IdLogro).Distinct().Count(),
                g.Key.PuntosAcumulados))
            .Where(r => r.TotalLogrosDesbloqueados >= 2)
            .OrderByDescending(r => r.PuntosAcumulados)
            .ToList();
    }

    // Q8 [B8]: Clubes activos con miembros, libros asignados y reuniones (LEFT JOIN)
    public async Task<IReadOnlyList<Q8ClubActivityDto>> ExecuteQ8Async(CancellationToken ct = default)
    {
        var flat = await (from cl in _db.ClubLectura.AsNoTracking()
                          join mc in _db.MiembroClub.AsNoTracking() on cl.IdClubLectura equals mc.IdClubLectura
                          join lc in _db.LibroClub.AsNoTracking() on cl.IdClubLectura equals lc.IdClubLectura into lcGrp
                          from lc in lcGrp.DefaultIfEmpty()
                          join rc in _db.ReunionClub.AsNoTracking() on cl.IdClubLectura equals rc.IdClubLectura into rcGrp
                          from rc in rcGrp.DefaultIfEmpty()
                          select new
                          {
                              cl.IdClubLectura,
                              cl.NombreClub,
                              cl.Privacidad,
                              mc.IdMiembroClub,
                              IdLibroClub = (long?)lc.IdLibroClub,
                              IdReunionClub = (long?)rc.IdReunionClub
                          })
            .ToListAsync(ct);

        return flat
            .GroupBy(x => new { x.IdClubLectura, x.NombreClub, x.Privacidad })
            .Select(g => new Q8ClubActivityDto(
                g.Key.IdClubLectura,
                g.Key.NombreClub,
                g.Key.Privacidad,
                g.Select(x => x.IdMiembroClub).Distinct().Count(),
                g.Where(x => x.IdLibroClub.HasValue).Select(x => x.IdLibroClub!.Value).Distinct().Count(),
                g.Where(x => x.IdReunionClub.HasValue).Select(x => x.IdReunionClub!.Value).Distinct().Count()))
            .Where(r => r.TotalMiembros >= 1)
            .OrderByDescending(r => r.TotalMiembros)
            .ThenByDescending(r => r.TotalReuniones)
            .ToList();
    }

    // Q9 [A3+B9]: Unión de incidentes de acceso (FALLIDO/BLOQUEADO) y auditoría de bajas lógicas (UNION ALL)
    public async Task<IReadOnlyList<Q9AuditSecurityTimelineDto>> ExecuteQ9Async(CancellationToken ct = default)
    {
        var secEvents = await (from ba in _db.BitacoraAcceso.AsNoTracking()
                               join u in _db.Usuario.AsNoTracking() on ba.IdUsuario equals u.IdUsuario into uGrp
                               from u in uGrp.DefaultIfEmpty()
                               where ba.Resultado == "FALLIDO" || ba.Resultado == "BLOQUEADO"
                               select new Q9AuditSecurityTimelineDto(
                                   "SEGURIDAD_ACCESO",
                                   ba.Resultado,
                                   u != null ? u.NombreUsuario : ba.CorreoIntentado,
                                   ba.IpOrigen,
                                   ba.MotivoFallo ?? "Sin detalle",
                                   ba.FechaEvento))
            .ToListAsync(ct);

        var auditEvents = await (from atx in _db.AuditoriaTransaccion.AsNoTracking()
                                 join u in _db.Usuario.AsNoTracking() on atx.IdUsuario equals u.IdUsuario into uGrp
                                 from u in uGrp.DefaultIfEmpty()
                                 where atx.TipoOperacion == "BAJA_LOGICA"
                                 select new Q9AuditSecurityTimelineDto(
                                     "AUDITORIA_DATOS",
                                     atx.TipoOperacion,
                                     u != null ? u.NombreUsuario : "SISTEMA",
                                     atx.IpOrigen ?? "127.0.0.1",
                                     atx.NombreTabla + " #" + atx.IdRegistroAfectado,
                                     atx.FechaOperacion))
            .ToListAsync(ct);

        return secEvents
            .Concat(auditEvents)
            .OrderByDescending(e => e.FechaUtc)
            .ToList();
    }

    // Q10 [A6+A7+B1]: División Relacional — Lectores con ciclos COMPLETADO en todos los formatos ('FISICO' y 'EBOOK')
    public async Task<IReadOnlyList<Q10MultiFormatCompletedReaderDto>> ExecuteQ10Async(CancellationToken ct = default) =>
        await _db.Usuario
            .AsNoTracking()
            .Where(u => !_db.FormatoLibro.Any(fl =>
                (fl.CodigoFormato == "FISICO" || fl.CodigoFormato == "EBOOK") &&
                !_db.EjemplarUsuario.Any(eu =>
                    eu.IdUsuario == u.IdUsuario &&
                    eu.IdEdicionNavigation.IdFormatoLibro == fl.IdFormatoLibro &&
                    eu.CicloLectura.Any(cl => cl.EstadoCiclo == "COMPLETADO"))))
            .OrderBy(u => u.IdUsuario)
            .Select(u => new Q10MultiFormatCompletedReaderDto(u.IdUsuario, u.NombreUsuario, u.Correo))
            .ToListAsync(ct);
}
