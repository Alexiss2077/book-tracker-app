using System.Text.Json;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Reading;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public interface IReadingTrackingService
{
    Task<ReadingDashboardViewModel> GetDashboardAsync(long userId, long? selectedEjemplarId, string? q, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateLugarLecturaAsync(long userId, string nombreLugar, string tipoAmbiente, CancellationToken cancellationToken = default);
    Task<ServiceResult> StartCycleAsync(long userId, long idEjemplarUsuario, bool esRelectura, CancellationToken cancellationToken = default);
    Task<SessionCompletionResult> CompleteSessionAsync(long userId, CompleteReadingSessionViewModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> CreateNoteAsync(long userId, CreateNoteViewModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> ToggleNotePrivacyAsync(long userId, long idNota, CancellationToken cancellationToken = default);
    Task<(byte[] Bytes, string ContentType, string FileName)?> GetNoteAttachmentAsync(long userId, long idAdjuntoNota, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateCitaAsync(long userId, CreateCitaViewModel model, CancellationToken cancellationToken = default);
}

public sealed class ReadingTrackingService : IReadingTrackingService
{
    private const long MaxAttachmentBytes = 5L * 1024 * 1024;
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };
    private static readonly JsonSerializerOptions PauseJsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly BookTrackerContext _db;
    private readonly IClock _clock;
    private readonly IWebHostEnvironment _env;

    public ReadingTrackingService(BookTrackerContext db, IClock clock, IWebHostEnvironment env)
    {
        _db = db;
        _clock = clock;
        _env = env;
    }

    private static TimeZoneInfo ResolveMexicoTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time (Mexico)");
        }
    }

    private static readonly TimeZoneInfo MexicoTimeZone = ResolveMexicoTimeZone();

    /// <summary>
    /// Las fechas con Kind=Unspecified (formularios HTML datetime-local) provienen de America/Mexico_City y se convierten a UTC.
    /// </summary>
    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(value, DateTimeKind.Unspecified), MexicoTimeZone)
    };

    private static DateTime ToMexicoLocal(DateTime utcValue)
    {
        var utc = utcValue.Kind == DateTimeKind.Utc
            ? utcValue
            : DateTime.SpecifyKind(utcValue, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, MexicoTimeZone);
    }

    public async Task<ReadingDashboardViewModel> GetDashboardAsync(
        long userId,
        long? selectedEjemplarId,
        string? q,
        CancellationToken cancellationToken = default)
    {
        var ejemplares = await _db.EjemplarUsuario
            .AsNoTracking()
            .Include(e => e.IdEdicionNavigation)
                .ThenInclude(ed => ed.IdLibroNavigation)
            .Include(e => e.IdEstadoLecturaNavigation)
            .Where(e => e.IdUsuario == userId)
            .OrderByDescending(e => e.FechaModificacion ?? e.FechaCreacion)
            .ToListAsync(cancellationToken);

        var ejIds = ejemplares.Select(e => e.IdEjemplarUsuario).ToList();

        var ciclos = ejIds.Count == 0
            ? []
            : await _db.CicloLectura
                .AsNoTracking()
                .Include(c => c.ProgresoLectura)
                .Where(c => ejIds.Contains(c.IdEjemplarUsuario))
                .OrderByDescending(c => c.EstadoCiclo == "EN_CURSO")
                .ThenByDescending(c => c.NumeroLectura)
                .ToListAsync(cancellationToken);

        var targetEjId = selectedEjemplarId ?? await PickDefaultEjemplarAsync(ejemplares, ciclos, cancellationToken);

        var cycleCards = new List<ReadingCycleSummaryViewModel>();
        foreach (var c in ciclos)
        {
            var ej = ejemplares.First(x => x.IdEjemplarUsuario == c.IdEjemplarUsuario);
            var latestProg = c.ProgresoLectura.OrderByDescending(p => p.FechaRegistro).ThenByDescending(p => p.IdProgresoLectura).FirstOrDefault();
            var totalPaginas = Math.Max(1, ej.IdEdicionNavigation.NumeroPaginas);
            // Un ciclo COMPLETADO es un libro terminado: 100 % (misma regla que el panel principal),
            // aunque su último registro de progreso no haya llegado a la última página
            var paginaActual = c.EstadoCiclo == "COMPLETADO" ? totalPaginas : latestProg?.PaginaActual ?? 0;
            var porcentajeCalculado = Math.Clamp(Math.Round((decimal)paginaActual / totalPaginas * 100m, 2), 0m, 100m);

            cycleCards.Add(new ReadingCycleSummaryViewModel
            {
                IdCicloLectura = c.IdCicloLectura,
                IdEjemplarUsuario = c.IdEjemplarUsuario,
                TituloLibro = ej.IdEdicionNavigation.IdLibroNavigation.TituloOriginal,
                UrlPortada = ej.IdEdicionNavigation.UrlPortada,
                NumeroLectura = c.NumeroLectura,
                EstadoCiclo = c.EstadoCiclo,
                PaginaActual = paginaActual,
                TotalPaginas = totalPaginas,
                PorcentajeAvance = porcentajeCalculado
            });
        }

        var activeCycle = targetEjId.HasValue
            ? cycleCards.FirstOrDefault(c => c.IdEjemplarUsuario == targetEjId.Value)
            : cycleCards.FirstOrDefault();

        var cycleIds = ciclos.Select(c => c.IdCicloLectura).ToList();

        var sessions = cycleIds.Count == 0
            ? []
            : (await _db.SesionLectura
                .AsNoTracking()
                .Include(s => s.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                        .ThenInclude(ej => ej.IdEdicionNavigation)
                            .ThenInclude(ed => ed.IdLibroNavigation)
                .Include(s => s.IdLugarLecturaNavigation)
                .Include(s => s.PausaSesionLectura)
                .Where(s => cycleIds.Contains(s.IdCicloLectura))
                .OrderByDescending(s => s.FechaInicio)
                .Take(25)
                .Select(s => new ReadingSessionRowViewModel
                {
                    IdSesionLectura = s.IdSesionLectura,
                    TituloLibro = s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal,
                    NumeroLectura = s.IdCicloLecturaNavigation.NumeroLectura,
                    Lugar = s.IdLugarLecturaNavigation != null ? s.IdLugarLecturaNavigation.NombreLugar : null,
                    FechaInicio = s.FechaInicio,
                    FechaFin = s.FechaFin,
                    PaginaInicio = s.PaginaInicio,
                    PaginaFin = s.PaginaFin,
                    MinutosNetos = s.MinutosNetos,
                    PaginasPorMinuto = s.PaginasPorMinuto,
                    CantidadPausas = s.PausaSesionLectura.Count
                })
                .ToListAsync(cancellationToken))
                .Select(s =>
                {
                    s.FechaInicioLocal = ToMexicoLocal(s.FechaInicio);
                    s.FechaFinLocal = s.FechaFin.HasValue ? ToMexicoLocal(s.FechaFin.Value) : null;
                    return s;
                })
                .ToList();

        // Regla B2: el usuario ve sus propias notas (públicas o privadas) y solo las notas NO privadas de otros lectores
        var notesQuery = _db.Nota
            .AsNoTracking()
            .Include(n => n.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                    .ThenInclude(ej => ej.IdEdicionNavigation)
                        .ThenInclude(ed => ed.IdLibroNavigation)
            .Include(n => n.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                    .ThenInclude(ej => ej.IdUsuarioNavigation)
            .Include(n => n.IdTipoNotaNavigation)
            .Include(n => n.NotaEtiqueta)
                .ThenInclude(ne => ne.IdEtiquetaNavigation)
            .Include(n => n.AdjuntoNota)
            .Where(n => !n.EsPrivada || n.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            notesQuery = notesQuery.Where(n =>
                n.TituloNota.ToLower().Contains(term) ||
                n.Contenido.ToLower().Contains(term) ||
                (n.Capitulo != null && n.Capitulo.ToLower().Contains(term)));
        }

        var notes = await notesQuery
            .OrderByDescending(n => n.FechaCreacion)
            .Take(30)
            .Select(n => new ReadingNoteCardViewModel
            {
                IdNota = n.IdNota,
                TituloLibro = n.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal,
                TipoNota = n.IdTipoNotaNavigation.NombreTipo,
                TituloNota = n.TituloNota,
                Contenido = n.Contenido,
                NumeroPagina = n.NumeroPagina,
                Capitulo = n.Capitulo,
                EsPrivada = n.EsPrivada,
                AutorNombre = n.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuarioNavigation.NombreUsuario,
                EsPropia = n.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId,
                FechaCreacion = n.FechaCreacion,
                Etiquetas = n.NotaEtiqueta.Select(ne => ne.IdEtiquetaNavigation.NombreEtiqueta).ToList(),
                IdAdjunto = n.AdjuntoNota.Select(a => (long?)a.IdAdjuntoNota).FirstOrDefault(),
                AdjuntoNombre = n.AdjuntoNota.Select(a => a.NombreArchivo).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var citasQuery = _db.Cita
            .AsNoTracking()
            .Include(c => c.IdCicloLecturaNavigation)
                .ThenInclude(ci => ci.IdEjemplarUsuarioNavigation)
                    .ThenInclude(ej => ej.IdEdicionNavigation)
                        .ThenInclude(ed => ed.IdLibroNavigation)
            .Where(c => c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            citasQuery = citasQuery.Where(c =>
                c.TextoCita.ToLower().Contains(term) ||
                (c.ComentarioPersonal != null && c.ComentarioPersonal.ToLower().Contains(term)));
        }

        var citas = await citasQuery
            .OrderByDescending(c => c.FechaCreacion)
            .Take(30)
            .Select(c => new ReadingCitaCardViewModel
            {
                IdCita = c.IdCita,
                TituloLibro = c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal,
                TextoCita = c.TextoCita,
                NumeroPagina = c.NumeroPagina,
                ComentarioPersonal = c.ComentarioPersonal,
                EsFavorita = c.EsFavorita,
                FechaCreacion = c.FechaCreacion
            })
            .ToListAsync(cancellationToken);

        var lugares = await _db.LugarLectura
            .AsNoTracking()
            .Where(l => l.IdUsuario == userId)
            .OrderBy(l => l.NombreLugar)
            .Select(l => new SelectListItem($"{l.NombreLugar} ({l.TipoAmbiente})", l.IdLugarLectura.ToString()))
            .ToListAsync(cancellationToken);

        var tiposNota = await _db.TipoNota
            .AsNoTracking()
            .OrderBy(t => t.IdTipoNota)
            .Select(t => new SelectListItem(t.NombreTipo, t.IdTipoNota.ToString()))
            .ToListAsync(cancellationToken);

        var etiquetas = await _db.Etiqueta
            .AsNoTracking()
            .Where(e => e.IdUsuario == userId)
            .OrderBy(e => e.NombreEtiqueta)
            .Select(e => new SelectListItem(e.NombreEtiqueta, e.IdEtiqueta.ToString()))
            .ToListAsync(cancellationToken);

        var currentStreak = await _db.RachaLectura
            .AsNoTracking()
            .Where(r => r.IdHabitoLecturaNavigation.IdUsuario == userId && r.EsRachaActual)
            .OrderByDescending(r => r.DiasConsecutivos)
            .Select(r => r.DiasConsecutivos)
            .FirstOrDefaultAsync(cancellationToken);

        return new ReadingDashboardViewModel
        {
            Q = q,
            SelectedEjemplarId = targetEjId,
            ActiveCycle = activeCycle,
            Cycles = cycleCards,
            Ejemplares = ejemplares.Select(e => new SelectListItem(
                $"{e.IdEdicionNavigation.IdLibroNavigation.TituloOriginal} ({e.IdEstadoLecturaNavigation.NombreEstado})",
                e.IdEjemplarUsuario.ToString(),
                targetEjId == e.IdEjemplarUsuario)).ToList(),
            LugaresLectura = lugares,
            TiposNota = tiposNota,
            Etiquetas = etiquetas,
            Sessions = sessions,
            Notes = notes,
            Citas = citas,
            RachaActualDias = currentStreak
        };
    }

    /// <summary>
    /// Libro que se abre en "Lectura y notas" cuando no se elige uno: el mismo que muestra el panel principal
    /// (ciclo en curso más reciente; si no hay, el marcado como "Leyendo actualmente"; si no, la última lectura).
    /// </summary>
    private async Task<long?> PickDefaultEjemplarAsync(
        List<EjemplarUsuario> ejemplares,
        List<CicloLectura> ciclos,
        CancellationToken cancellationToken)
    {
        if (ejemplares.Count == 0) return null;

        var cycleIds = ciclos.Select(c => c.IdCicloLectura).ToList();
        var lastSession = cycleIds.Count == 0
            ? new Dictionary<long, DateTime>()
            : await _db.SesionLectura
                .AsNoTracking()
                .Where(s => cycleIds.Contains(s.IdCicloLectura))
                .GroupBy(s => s.IdCicloLectura)
                .Select(g => new { g.Key, Ultima = g.Max(s => s.FechaInicio) })
                .ToDictionaryAsync(x => x.Key, x => x.Ultima, cancellationToken);

        DateTime LastActivity(CicloLectura c) =>
            lastSession.TryGetValue(c.IdCicloLectura, out var t) ? t : c.FechaInicio.ToDateTime(TimeOnly.MinValue);

        var enCurso = ciclos.Where(c => c.EstadoCiclo == "EN_CURSO").OrderByDescending(LastActivity).FirstOrDefault();
        if (enCurso is not null) return enCurso.IdEjemplarUsuario;

        // ejemplares ya viene ordenado por última modificación, igual que en el panel principal
        var marcado = ejemplares.FirstOrDefault(e => e.IdEstadoLecturaNavigation.CodigoEstado is "LEYENDO" or "RELEYENDO");
        if (marcado is not null) return marcado.IdEjemplarUsuario;

        return ciclos.OrderByDescending(LastActivity).FirstOrDefault()?.IdEjemplarUsuario ?? ejemplares[0].IdEjemplarUsuario;
    }

    public async Task<ServiceResult> CreateLugarLecturaAsync(
        long userId,
        string nombreLugar,
        string tipoAmbiente,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreLugar))
        {
            return new ServiceResult(false, "El nombre del lugar de lectura es obligatorio.");
        }

        var normalized = nombreLugar.Trim();
        var exists = await _db.LugarLectura.AnyAsync(l => l.IdUsuario == userId && l.NombreLugar == normalized, cancellationToken);
        if (exists)
        {
            return new ServiceResult(false, $"Ya existe un lugar llamado '{normalized}'.");
        }

        var lugar = new LugarLectura
        {
            IdUsuario = userId,
            NombreLugar = normalized,
            TipoAmbiente = string.IsNullOrWhiteSpace(tipoAmbiente) ? "INTERIOR" : tipoAmbiente.Trim().ToUpperInvariant()
        };
        _db.LugarLectura.Add(lugar);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Lugar '{normalized}' agregado.", lugar.IdLugarLectura);
    }

    public async Task<ServiceResult> StartCycleAsync(
        long userId,
        long idEjemplarUsuario,
        bool esRelectura,
        CancellationToken cancellationToken = default)
    {
        var ej = await _db.EjemplarUsuario
            .FirstOrDefaultAsync(e => e.IdEjemplarUsuario == idEjemplarUsuario && e.IdUsuario == userId, cancellationToken);
        if (ej is null)
        {
            return new ServiceResult(false, "Ejemplar no encontrado.");
        }

        var existingOpen = await _db.CicloLectura
            .FirstOrDefaultAsync(c => c.IdEjemplarUsuario == idEjemplarUsuario && c.EstadoCiclo == "EN_CURSO", cancellationToken);
        if (existingOpen is not null && !esRelectura)
        {
            return new ServiceResult(true, $"Ciclo #{existingOpen.NumeroLectura} ya activo.", existingOpen.IdCicloLectura);
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow);
        if (existingOpen is not null)
        {
            existingOpen.EstadoCiclo = "COMPLETADO";
            existingOpen.FechaFin ??= today;
        }

        var maxNum = await _db.CicloLectura
            .IgnoreQueryFilters()
            .Where(c => c.IdEjemplarUsuario == idEjemplarUsuario)
            .Select(c => (int?)c.NumeroLectura)
            .MaxAsync(cancellationToken) ?? 0;

        var targetStateCode = esRelectura ? "RELEYENDO" : "LEYENDO";
        var targetStateId = await _db.EstadoLectura
            .Where(s => s.CodigoEstado == targetStateCode)
            .Select(s => s.IdEstadoLectura)
            .FirstOrDefaultAsync(cancellationToken);
        if (targetStateId > 0)
        {
            ej.IdEstadoLectura = targetStateId;
        }

        var ciclo = new CicloLectura
        {
            IdEjemplarUsuario = idEjemplarUsuario,
            NumeroLectura = maxNum + 1,
            FechaInicio = today,
            EstadoCiclo = "EN_CURSO",
            Descripcion = esRelectura ? $"Relectura #{maxNum + 1}" : "Lectura inicial"
        };
        _db.CicloLectura.Add(ciclo);
        await _db.SaveChangesAsync(cancellationToken);

        return new ServiceResult(true, $"Ciclo de lectura #{ciclo.NumeroLectura} iniciado.", ciclo.IdCicloLectura);
    }

    public async Task<SessionCompletionResult> CompleteSessionAsync(
        long userId,
        CompleteReadingSessionViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (model.PaginaFin < model.PaginaInicio)
        {
            return new SessionCompletionResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status422UnprocessableEntity,
                Message = "La página final debe ser mayor o igual a la página inicial."
            };
        }

        var inicioUtc = EnsureUtc(model.FechaInicio);
        var finUtc = EnsureUtc(model.FechaFin);
        if (finUtc <= inicioUtc)
        {
            return new SessionCompletionResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status422UnprocessableEntity,
                Message = "La hora de finalización debe ser estrictamente posterior a la hora de inicio."
            };
        }

        var ej = await _db.EjemplarUsuario
            .Include(e => e.IdEdicionNavigation)
            .FirstOrDefaultAsync(e => e.IdEjemplarUsuario == model.IdEjemplarUsuario && e.IdUsuario == userId, cancellationToken);
        if (ej is null)
        {
            return new SessionCompletionResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status404NotFound,
                Message = "El ejemplar no pertenece a tu biblioteca."
            };
        }

        var pausas = new List<PauseIntervalInput>();
        if (!string.IsNullOrWhiteSpace(model.PausasJson))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<PauseIntervalInput>>(model.PausasJson, PauseJsonOptions);
                if (parsed is not null)
                {
                    pausas.AddRange(parsed);
                }
            }
            catch (JsonException)
            {
                return new SessionCompletionResult
                {
                    Succeeded = false,
                    StatusCode = StatusCodes.Status400BadRequest,
                    Message = "El formato JSON de pausas es inválido."
                };
            }
        }

        var totalSeconds = Math.Max(0, (finUtc - inicioUtc).TotalSeconds);
        double pausedSeconds = 0;
        foreach (var p in pausas)
        {
            if (p.SegundosPausa > 0)
            {
                pausedSeconds += p.SegundosPausa;
            }
            else if (p.HoraFin.HasValue)
            {
                var pStart = EnsureUtc(p.HoraInicio);
                var pEnd = EnsureUtc(p.HoraFin.Value);
                if (pEnd > pStart)
                {
                    p.SegundosPausa = (int)Math.Round((pEnd - pStart).TotalSeconds, MidpointRounding.AwayFromZero);
                    pausedSeconds += p.SegundosPausa;
                }
            }
        }

        var netSeconds = Math.Max(0, totalSeconds - pausedSeconds);
        if (netSeconds < 60)
        {
            return new SessionCompletionResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status422UnprocessableEntity,
                Message = "La sesión debe tener al menos 1 minuto neto de lectura efectiva (descontando pausas)."
            };
        }

        var netMinutes = (int)Math.Round(netSeconds / 60.0, MidpointRounding.AwayFromZero);

        var paginasLeidas = model.PaginaFin - model.PaginaInicio;
        var ppm = netMinutes > 0
            ? Math.Round(paginasLeidas / (decimal)netMinutes, 2, MidpointRounding.AwayFromZero)
            : 0m;
        ppm = Math.Clamp(ppm, 0m, 9999.99m);

        var utcNow = _clock.UtcNow;
        var today = DateOnly.FromDateTime(utcNow);
        var totalPaginas = Math.Max(1, ej.IdEdicionNavigation.NumeroPaginas);
        var cappedPage = Math.Min(model.PaginaFin, totalPaginas);
        var porcentaje = Math.Clamp(Math.Round((decimal)cappedPage / totalPaginas * 100m, 2), 0m, 100m);

        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);

        // Obtener ciclo activo EN_CURSO o bloquear si el más reciente ya está COMPLETADO
        var ciclo = await _db.CicloLectura
            .Where(c => c.IdEjemplarUsuario == ej.IdEjemplarUsuario)
            .OrderByDescending(c => c.EstadoCiclo == "EN_CURSO")
            .ThenByDescending(c => c.NumeroLectura)
            .FirstOrDefaultAsync(cancellationToken);

        if (ciclo is not null && ciclo.EstadoCiclo == "COMPLETADO")
        {
            await tx.RollbackAsync(cancellationToken);
            return new SessionCompletionResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status409Conflict,
                Message = "El ciclo de lectura actual está COMPLETADO. Inicia un ciclo de relectura antes de registrar una nueva sesión."
            };
        }

        // Una persona no lee dos sesiones a la vez: se rechaza un horario que se cruza con otra sesión suya
        // (evita, por ejemplo, guardar dos veces la misma lectura o una sesión inventada encima de otra)
        var traslape = await _db.SesionLectura
            .AsNoTracking()
            .Where(s => s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId
                        && s.FechaInicio < finUtc
                        && (s.FechaFin ?? s.FechaInicio) > inicioUtc)
            .OrderBy(s => s.FechaInicio)
            .Select(s => new
            {
                s.FechaInicio,
                s.FechaFin,
                Titulo = s.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdEdicionNavigation.IdLibroNavigation.TituloOriginal
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (traslape is not null)
        {
            await tx.RollbackAsync(cancellationToken);
            var tIni = ToMexicoLocal(traslape.FechaInicio);
            var tFin = ToMexicoLocal(traslape.FechaFin ?? traslape.FechaInicio);
            return new SessionCompletionResult
            {
                Succeeded = false,
                StatusCode = StatusCodes.Status409Conflict,
                Message = $"Ese horario se cruza con una sesión que ya registraste ({traslape.Titulo}, {tIni:dd/MM HH:mm}–{tFin:HH:mm}, hora México). " +
                          "Revisa la hora de inicio y fin; si ya guardaste esta lectura, no hace falta guardarla otra vez."
            };
        }

        if (ciclo is null)
        {
            ciclo = new CicloLectura
            {
                IdEjemplarUsuario = ej.IdEjemplarUsuario,
                NumeroLectura = 1,
                FechaInicio = today,
                EstadoCiclo = "EN_CURSO",
                Descripcion = "Ciclo iniciado automáticamente desde cronómetro"
            };
            _db.CicloLectura.Add(ciclo);
            await _db.SaveChangesAsync(cancellationToken);
        }

        // Lugar opcional nuevo o existente
        var lugarId = model.IdLugarLectura;
        if (!lugarId.HasValue && !string.IsNullOrWhiteSpace(model.NuevoLugarNombre))
        {
            var nombreLugar = model.NuevoLugarNombre.Trim();
            var existingLugar = await _db.LugarLectura
                .FirstOrDefaultAsync(l => l.IdUsuario == userId && l.NombreLugar == nombreLugar, cancellationToken);
            if (existingLugar is not null)
            {
                lugarId = existingLugar.IdLugarLectura;
            }
            else
            {
                var nuevoLugar = new LugarLectura
                {
                    IdUsuario = userId,
                    NombreLugar = nombreLugar,
                    TipoAmbiente = "INTERIOR"
                };
                _db.LugarLectura.Add(nuevoLugar);
                await _db.SaveChangesAsync(cancellationToken);
                lugarId = nuevoLugar.IdLugarLectura;
            }
        }

        var sesion = new SesionLectura
        {
            IdCicloLectura = ciclo.IdCicloLectura,
            IdLugarLectura = lugarId,
            FechaInicio = inicioUtc,
            FechaFin = finUtc,
            PaginaInicio = model.PaginaInicio,
            PaginaFin = model.PaginaFin,
            MinutosNetos = netMinutes,
            PaginasPorMinuto = ppm,
            Descripcion = string.IsNullOrWhiteSpace(model.Descripcion)
                ? $"Sesión cronometrada ({netMinutes} min, {ppm:0.##} ppm)"
                : model.Descripcion.Trim()
        };
        _db.SesionLectura.Add(sesion);
        await _db.SaveChangesAsync(cancellationToken);

        foreach (var p in pausas)
        {
            var pStart = EnsureUtc(p.HoraInicio);
            var pEnd = p.HoraFin.HasValue ? EnsureUtc(p.HoraFin.Value) : pStart.AddSeconds(Math.Max(0, p.SegundosPausa));
            _db.PausaSesionLectura.Add(new PausaSesionLectura
            {
                IdSesionLectura = sesion.IdSesionLectura,
                HoraInicioPausa = pStart,
                HoraFinPausa = pEnd,
                SegundosPausa = Math.Max(0, p.SegundosPausa),
                Descripcion = string.IsNullOrWhiteSpace(p.Motivo) ? "Pausa de lectura" : p.Motivo.Trim()
            });
        }

        _db.ProgresoLectura.Add(new ProgresoLectura
        {
            IdCicloLectura = ciclo.IdCicloLectura,
            IdSesionLectura = sesion.IdSesionLectura,
            PaginaActual = model.PaginaFin,
            PorcentajeAvance = porcentaje,
            FechaRegistro = utcNow,
            Descripcion = $"Avance {porcentaje:0.##}%"
        });

        // Actualizar hábito diario y evaluar continuidad de racha (S04 paso 4 y 5)
        var rachaActualDias = await UpdateHabitsAndStreakInTxAsync(userId, today, netMinutes, sesion.IdSesionLectura, cancellationToken);

        // Actualizar progreso en metas activas (PAGINAS_MES / MINUTOS_SEM)
        await UpdateActiveGoalsInTxAsync(userId, today, paginasLeidas, netMinutes, model.PaginaFin >= totalPaginas ? 1 : 0, cancellationToken);

        var libroCompletado = model.PaginaFin >= totalPaginas;
        var logroDesbloqueado = false;

        if (libroCompletado)
        {
            var estadoLeidoId = await _db.EstadoLectura
                .Where(e => e.CodigoEstado == "LEIDO")
                .Select(e => e.IdEstadoLectura)
                .FirstOrDefaultAsync(cancellationToken);
            if (estadoLeidoId > 0)
            {
                ej.IdEstadoLectura = estadoLeidoId;
            }

            ciclo.EstadoCiclo = "COMPLETADO";
            ciclo.FechaFin = today;

            var primerLibro = await _db.Logro.FirstOrDefaultAsync(l => l.CodigoLogro == "PRIMER_LIBRO", cancellationToken);
            if (primerLibro is not null)
            {
                var yaTiene = await _db.LogroUsuario
                    .IgnoreQueryFilters()
                    .AnyAsync(lu => lu.IdUsuario == userId && lu.IdLogro == primerLibro.IdLogro, cancellationToken);
                if (!yaTiene)
                {
                    _db.LogroUsuario.Add(new LogroUsuario
                    {
                        IdUsuario = userId,
                        IdLogro = primerLibro.IdLogro,
                        FechaObtencion = utcNow,
                        Descripcion = "Desbloqueado al concluir libro al 100% en sesión S04"
                    });
                    _db.MovimientoPuntos.Add(new MovimientoPuntos
                    {
                        IdUsuario = userId,
                        IdLogro = primerLibro.IdLogro,
                        TipoMovimiento = "GANANCIA",
                        CantidadPuntos = primerLibro.PuntosRecompensa,
                        Motivo = $"Logro {primerLibro.NombreLogro} desbloqueado",
                        FechaMovimiento = utcNow
                    });
                    logroDesbloqueado = true;
                }
            }
        }
        else if (ej.IdEstadoLecturaNavigation?.CodigoEstado == "POR_LEER")
        {
            var leyendoId = await _db.EstadoLectura.Where(e => e.CodigoEstado == "LEYENDO").Select(e => e.IdEstadoLectura).FirstOrDefaultAsync(cancellationToken);
            if (leyendoId > 0) ej.IdEstadoLectura = leyendoId;
        }

        _db.AuditoriaTransaccion.Add(new AuditoriaTransaccion
        {
            IdUsuario = userId,
            NombreTabla = "sesion_lectura",
            IdRegistroAfectado = sesion.IdSesionLectura,
            TipoOperacion = "INSERT",
            FechaOperacion = utcNow,
            Descripcion = $"Sesión S04: {netMinutes} min netos, {paginasLeidas} págs ({ppm:0.##} ppm), racha {rachaActualDias} días"
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new SessionCompletionResult
        {
            Succeeded = true,
            StatusCode = StatusCodes.Status201Created,
            IdSesionLectura = sesion.IdSesionLectura,
            MinutosNetos = netMinutes,
            PaginasPorMinuto = ppm,
            PorcentajeAvance = porcentaje,
            RachaActualDias = rachaActualDias,
            LibroCompletado = libroCompletado,
            LogroDesbloqueado = logroDesbloqueado,
            Message = $"Sesión registrada: {netMinutes} min netos, {ppm:0.##} páginas/min, avance {porcentaje:0.##}%."
        };
    }

    private async Task<int> UpdateHabitsAndStreakInTxAsync(
        long userId,
        DateOnly today,
        int netMinutes,
        long sesionId,
        CancellationToken cancellationToken)
    {
        var habito = await _db.HabitoLectura
            .Where(h => h.IdUsuario == userId && h.ActivoHabito)
            .OrderBy(h => h.IdHabitoLectura)
            .FirstOrDefaultAsync(cancellationToken);

        if (habito is null)
        {
            return 0;
        }

        var registro = await _db.RegistroHabito
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.IdHabitoLectura == habito.IdHabitoLectura && r.FechaCumplimiento == today, cancellationToken);

        var wasMet = registro is not null && registro.Estatus == "ACTIVO" && registro.Cumplido;
        if (registro is null)
        {
            var isMet = netMinutes >= habito.MinutosObjetivoDiario;
            registro = new RegistroHabito
            {
                IdHabitoLectura = habito.IdHabitoLectura,
                IdSesionLectura = sesionId,
                FechaCumplimiento = today,
                MinutosRegistrados = netMinutes,
                Cumplido = isMet,
                Descripcion = isMet ? "Objetivo diario cumplido desde sesión S04" : "Avance parcial de hábito"
            };
            _db.RegistroHabito.Add(registro);
        }
        else if (registro.Estatus != "ACTIVO")
        {
            var isMet = netMinutes >= habito.MinutosObjetivoDiario;
            registro.Estatus = "ACTIVO";
            registro.EliminadoPor = null;
            registro.FechaEliminacion = null;
            registro.IdSesionLectura = sesionId;
            registro.MinutosRegistrados = netMinutes;
            registro.Cumplido = isMet;
            registro.Descripcion = isMet ? "Objetivo diario cumplido desde sesión S04" : "Avance parcial de hábito";
        }
        else
        {
            registro.MinutosRegistrados += netMinutes;
            registro.IdSesionLectura = sesionId;
            if (registro.MinutosRegistrados >= habito.MinutosObjetivoDiario)
            {
                registro.Cumplido = true;
            }
        }

        var activeStreak = await _db.RachaLectura
            .Where(r => r.IdHabitoLectura == habito.IdHabitoLectura && r.EsRachaActual)
            .OrderByDescending(r => r.FechaInicioRacha)
            .FirstOrDefaultAsync(cancellationToken);

        if (!wasMet && registro.Cumplido)
        {
            if (activeStreak is not null && activeStreak.FechaFinRacha == today.AddDays(-1))
            {
                activeStreak.DiasConsecutivos += 1;
                activeStreak.FechaFinRacha = today;
            }
            else if (activeStreak is not null && activeStreak.FechaFinRacha == today)
            {
                // Ya contabilizada hoy
            }
            else
            {
                if (activeStreak is not null)
                {
                    activeStreak.EsRachaActual = false;
                }
                activeStreak = new RachaLectura
                {
                    IdHabitoLectura = habito.IdHabitoLectura,
                    FechaInicioRacha = today,
                    FechaFinRacha = today,
                    DiasConsecutivos = 1,
                    EsRachaActual = true,
                    Descripcion = "Racha iniciada por cumplimiento diario"
                };
                _db.RachaLectura.Add(activeStreak);
            }
        }

        return activeStreak?.DiasConsecutivos ?? 0;
    }

    private async Task UpdateActiveGoalsInTxAsync(
        long userId,
        DateOnly today,
        int paginasLeidas,
        int netMinutes,
        int librosCompletadosDelta,
        CancellationToken cancellationToken)
    {
        var activeGoals = await _db.MetaLectura
            .Include(m => m.IdTipoMetaNavigation)
            .Include(m => m.ProgresoMeta)
            .Where(m => m.IdUsuario == userId && m.EstadoMeta == "EN_PROGRESO" && m.FechaInicio <= today && m.FechaFin >= today)
            .ToListAsync(cancellationToken);

        foreach (var meta in activeGoals)
        {
            var delta = meta.IdTipoMetaNavigation.CodigoTipo switch
            {
                "PAGINAS_MES" => paginasLeidas,
                "MINUTOS_SEM" => netMinutes,
                "LIBROS_ANUAL" or "CLASICOS" => librosCompletadosDelta,
                _ => 0
            };

            if (delta <= 0) continue;

            var lastVal = meta.ProgresoMeta
                .OrderByDescending(p => p.FechaCorte)
                .ThenByDescending(p => p.IdProgresoMeta)
                .Select(p => p.ValorAcumulado)
                .FirstOrDefault();

            var nextVal = lastVal + delta;
            var pct = Math.Clamp(Math.Round((decimal)nextVal / meta.ValorObjetivo * 100m, 2), 0m, 100m);

            _db.ProgresoMeta.Add(new ProgresoMeta
            {
                IdMetaLectura = meta.IdMetaLectura,
                ValorAcumulado = nextVal,
                PorcentajeCumplimiento = pct,
                FechaCorte = today,
                Descripcion = $"Actualizado automáticamente (+{delta})"
            });

            if (nextVal >= meta.ValorObjetivo)
            {
                meta.EstadoMeta = "CUMPLIDA";
            }
        }
    }

    public async Task<ServiceResult> CreateNoteAsync(
        long userId,
        CreateNoteViewModel model,
        CancellationToken cancellationToken = default)
    {
        var ciclo = await _db.CicloLectura
            .Include(c => c.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(c => c.IdCicloLectura == model.IdCicloLectura &&
                                      c.IdEjemplarUsuarioNavigation.IdUsuario == userId, cancellationToken);
        if (ciclo is null)
        {
            return new ServiceResult(false, "El ciclo de lectura no pertenece al usuario.");
        }

        byte[]? attachmentBytes = null;
        string? attachmentExt = null;
        string? attachmentMime = null;
        string? originalFileName = null;

        if (model.Adjunto is not null && model.Adjunto.Length > 0)
        {
            if (model.Adjunto.Length > MaxAttachmentBytes)
            {
                return new ServiceResult(false, "La imagen adjunta excede el límite de 5 MB.");
            }

            attachmentExt = Path.GetExtension(model.Adjunto.FileName);
            if (string.IsNullOrEmpty(attachmentExt) || !AllowedImageExtensions.Contains(attachmentExt))
            {
                return new ServiceResult(false, "Solo se permiten imágenes JPG o PNG como adjunto de nota.");
            }

            attachmentMime = attachmentExt.Equals(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
            originalFileName = Path.GetFileName(model.Adjunto.FileName);

            await using var ms = new MemoryStream();
            await model.Adjunto.CopyToAsync(ms, cancellationToken);
            attachmentBytes = ms.ToArray();
        }

        var nota = new Nota
        {
            IdCicloLectura = model.IdCicloLectura,
            IdTipoNota = model.IdTipoNota,
            TituloNota = model.TituloNota.Trim(),
            Contenido = model.Contenido.Trim(),
            NumeroPagina = model.NumeroPagina,
            Capitulo = string.IsNullOrWhiteSpace(model.Capitulo) ? null : model.Capitulo.Trim(),
            EsPrivada = model.EsPrivada
        };
        _db.Nota.Add(nota);
        await _db.SaveChangesAsync(cancellationToken);

        if (model.IdEtiqueta.HasValue)
        {
            var tagOwned = await _db.Etiqueta.AnyAsync(e => e.IdEtiqueta == model.IdEtiqueta.Value && e.IdUsuario == userId, cancellationToken);
            if (tagOwned)
            {
                _db.NotaEtiqueta.Add(new NotaEtiqueta
                {
                    IdNota = nota.IdNota,
                    IdEtiqueta = model.IdEtiqueta.Value
                });
            }
        }

        if (attachmentBytes is not null && attachmentExt is not null && attachmentMime is not null && originalFileName is not null)
        {
            var dir = Path.Combine(_env.ContentRootPath, "App_Data", "NoteAttachments");
            Directory.CreateDirectory(dir);
            var stored = $"note_{nota.IdNota}_{Guid.NewGuid():N}{attachmentExt.ToLowerInvariant()}";
            var fullPath = Path.Combine(dir, stored);
            await File.WriteAllBytesAsync(fullPath, attachmentBytes, cancellationToken);

            _db.AdjuntoNota.Add(new AdjuntoNota
            {
                IdNota = nota.IdNota,
                NombreArchivo = originalFileName,
                TipoMime = attachmentMime,
                RutaArchivo = fullPath,
                TamanoBytes = attachmentBytes.LongLength
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Nota '{nota.TituloNota}' guardada ({(nota.EsPrivada ? "privada" : "pública")}).", nota.IdNota);
    }

    public async Task<ServiceResult> ToggleNotePrivacyAsync(
        long userId,
        long idNota,
        CancellationToken cancellationToken = default)
    {
        var nota = await _db.Nota
            .FirstOrDefaultAsync(n => n.IdNota == idNota && n.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == userId, cancellationToken);
        if (nota is null)
        {
            return new ServiceResult(false, "Nota no encontrada.");
        }

        nota.EsPrivada = !nota.EsPrivada;
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Visibilidad de la nota cambiada a {(nota.EsPrivada ? "privada" : "pública")}.");
    }

    public async Task<(byte[] Bytes, string ContentType, string FileName)?> GetNoteAttachmentAsync(
        long userId,
        long idAdjuntoNota,
        CancellationToken cancellationToken = default)
    {
        var adj = await _db.AdjuntoNota
            .AsNoTracking()
            .Include(a => a.IdNotaNavigation)
                .ThenInclude(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
            .FirstOrDefaultAsync(a => a.IdAdjuntoNota == idAdjuntoNota, cancellationToken);
        if (adj is null) return null;

        var ownerId = adj.IdNotaNavigation.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario;
        if (adj.IdNotaNavigation.EsPrivada && ownerId != userId)
        {
            return null;
        }

        var path = ResolveAttachmentPath(adj.RutaArchivo);
        if (path is null) return null;
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
        return (bytes, adj.TipoMime, adj.NombreArchivo);
    }

    /// <summary>
    /// Los adjuntos subidos guardan su ruta física completa. Los de los datos de muestra (02 DML) usan la ruta
    /// virtual "/vault/notas/archivo.png", que se resuelve contra DatosMuestra/notas dentro del proyecto.
    /// </summary>
    private string? ResolveAttachmentPath(string rutaArchivo)
    {
        if (string.IsNullOrWhiteSpace(rutaArchivo)) return null;

        const string SampleVirtualDir = "/vault/notas/";
        if (rutaArchivo.StartsWith(SampleVirtualDir, StringComparison.OrdinalIgnoreCase))
        {
            // GetFileName descarta cualquier segmento de directorio (evita salir de la carpeta de muestras)
            var sample = Path.Combine(_env.ContentRootPath, "DatosMuestra", "notas", Path.GetFileName(rutaArchivo));
            return File.Exists(sample) ? sample : null;
        }

        return File.Exists(rutaArchivo) ? rutaArchivo : null;
    }

    public async Task<ServiceResult> CreateCitaAsync(
        long userId,
        CreateCitaViewModel model,
        CancellationToken cancellationToken = default)
    {
        var owned = await _db.CicloLectura.AnyAsync(c =>
            c.IdCicloLectura == model.IdCicloLectura &&
            c.IdEjemplarUsuarioNavigation.IdUsuario == userId, cancellationToken);
        if (!owned)
        {
            return new ServiceResult(false, "El ciclo de lectura no pertenece al usuario.");
        }

        var cita = new Cita
        {
            IdCicloLectura = model.IdCicloLectura,
            TextoCita = model.TextoCita.Trim(),
            NumeroPagina = model.NumeroPagina,
            ComentarioPersonal = string.IsNullOrWhiteSpace(model.ComentarioPersonal) ? null : model.ComentarioPersonal.Trim(),
            EsFavorita = model.EsFavorita
        };
        _db.Cita.Add(cita);
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, "Cita guardada en tu cuaderno de lectura.", cita.IdCita);
    }
}
