using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Reading;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public interface IHabitGoalService
{
    Task<HabitsGoalsDashboardViewModel> GetDashboardAsync(long userId, CancellationToken cancellationToken = default);
    Task<ServiceResult> CreateMetaAsync(long userId, CreateMetaViewModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> AddMetaProgressAsync(long userId, long idMetaLectura, int incremento, CancellationToken cancellationToken = default);
    Task<ServiceResult> CloseMetaAsync(long userId, long idMetaLectura, string estadoFinal, CancellationToken cancellationToken = default);

    Task<ServiceResult> CreateHabitoAsync(long userId, CreateHabitoViewModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> LogHabitAsync(long userId, long idHabitoLectura, int minutosRegistrados, DateOnly? fecha, CancellationToken cancellationToken = default);
}

public sealed class HabitGoalService : IHabitGoalService
{
    private readonly BookTrackerContext _db;
    private readonly IClock _clock;

    public HabitGoalService(BookTrackerContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<HabitsGoalsDashboardViewModel> GetDashboardAsync(long userId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow);

        var metasRaw = await _db.MetaLectura
            .AsNoTracking()
            .Include(m => m.IdTipoMetaNavigation)
            .Include(m => m.ProgresoMeta)
            .Where(m => m.IdUsuario == userId)
            .OrderByDescending(m => m.EstadoMeta == "EN_PROGRESO")
            .ThenByDescending(m => m.FechaFin)
            .ToListAsync(cancellationToken);

        var metas = metasRaw.Select(m =>
        {
            var latest = m.ProgresoMeta
                .OrderByDescending(p => p.FechaCorte)
                .ThenByDescending(p => p.IdProgresoMeta)
                .FirstOrDefault();

            return new MetaGoalCardViewModel
            {
                IdMetaLectura = m.IdMetaLectura,
                TituloMeta = m.TituloMeta,
                TipoMeta = m.IdTipoMetaNavigation.NombreTipo,
                Unidad = m.IdTipoMetaNavigation.UnidadMedida,
                ValorObjetivo = m.ValorObjetivo,
                ValorAcumulado = latest?.ValorAcumulado ?? 0,
                PorcentajeCumplimiento = latest?.PorcentajeCumplimiento ?? 0m,
                FechaInicio = m.FechaInicio,
                FechaFin = m.FechaFin,
                EstadoMeta = m.EstadoMeta
            };
        }).ToList();

        var habitosRaw = await _db.HabitoLectura
            .AsNoTracking()
            .Include(h => h.HabitoProgramacion)
            .Include(h => h.RegistroHabito)
            .Include(h => h.RachaLectura)
            .Where(h => h.IdUsuario == userId)
            .OrderByDescending(h => h.ActivoHabito)
            .ThenBy(h => h.IdHabitoLectura)
            .ToListAsync(cancellationToken);

        var habitos = habitosRaw.Select(h =>
        {
            var todayReg = h.RegistroHabito.FirstOrDefault(r => r.FechaCumplimiento == today);
            var currentStreak = h.RachaLectura
                .Where(r => r.EsRachaActual)
                .OrderByDescending(r => r.DiasConsecutivos)
                .Select(r => r.DiasConsecutivos)
                .FirstOrDefault();
            var bestStreak = h.RachaLectura
                .Select(r => r.DiasConsecutivos)
                .DefaultIfEmpty(0)
                .Max();

            return new HabitCardViewModel
            {
                IdHabitoLectura = h.IdHabitoLectura,
                NombreHabito = h.NombreHabito,
                MinutosObjetivoDiario = h.MinutosObjetivoDiario,
                FechaInicio = h.FechaInicio,
                ActivoHabito = h.ActivoHabito,
                DiasConsecutivosActual = currentStreak,
                MejorRachaDias = bestStreak,
                MinutosHoy = todayReg?.MinutosRegistrados ?? 0,
                CumplidoHoy = todayReg?.Cumplido ?? false,
                Horarios = h.HabitoProgramacion
                    .OrderBy(p => p.DiaSemana)
                    .ThenBy(p => p.HoraProgramada)
                    .Select(p => $"{DayName(p.DiaSemana)} {p.HoraProgramada:HH\\:mm}")
                    .ToList()
            };
        }).ToList();

        var tiposMeta = await _db.TipoMeta
            .AsNoTracking()
            .OrderBy(t => t.IdTipoMeta)
            .Select(t => new SelectListItem($"{t.NombreTipo} ({t.UnidadMedida})", t.IdTipoMeta.ToString()))
            .ToListAsync(cancellationToken);

        return new HabitsGoalsDashboardViewModel
        {
            Metas = metas,
            Habitos = habitos,
            TiposMeta = tiposMeta
        };
    }

    public async Task<ServiceResult> CreateMetaAsync(long userId, CreateMetaViewModel model, CancellationToken cancellationToken = default)
    {
        if (model.FechaFin < model.FechaInicio)
        {
            return new ServiceResult(false, "La fecha final de la meta no puede ser anterior a la fecha de inicio.");
        }

        var meta = new MetaLectura
        {
            IdUsuario = userId,
            IdTipoMeta = model.IdTipoMeta,
            TituloMeta = model.TituloMeta.Trim(),
            ValorObjetivo = model.ValorObjetivo,
            FechaInicio = model.FechaInicio,
            FechaFin = model.FechaFin,
            EstadoMeta = "EN_PROGRESO"
        };
        _db.MetaLectura.Add(meta);
        await _db.SaveChangesAsync(cancellationToken);

        _db.ProgresoMeta.Add(new ProgresoMeta
        {
            IdMetaLectura = meta.IdMetaLectura,
            ValorAcumulado = 0,
            PorcentajeCumplimiento = 0m,
            FechaCorte = DateOnly.FromDateTime(_clock.UtcNow),
            Descripcion = "Corte inicial de meta"
        });
        await _db.SaveChangesAsync(cancellationToken);

        return new ServiceResult(true, $"Meta '{meta.TituloMeta}' creada correctamente.", meta.IdMetaLectura);
    }

    public async Task<ServiceResult> AddMetaProgressAsync(
        long userId,
        long idMetaLectura,
        int incremento,
        CancellationToken cancellationToken = default)
    {
        if (incremento <= 0)
        {
            return new ServiceResult(false, "El incremento debe ser mayor a cero.");
        }

        var meta = await _db.MetaLectura
            .Include(m => m.ProgresoMeta)
            .FirstOrDefaultAsync(m => m.IdMetaLectura == idMetaLectura && m.IdUsuario == userId, cancellationToken);
        if (meta is null)
        {
            return new ServiceResult(false, "Meta no encontrada.");
        }

        var lastVal = meta.ProgresoMeta
            .OrderByDescending(p => p.FechaCorte)
            .ThenByDescending(p => p.IdProgresoMeta)
            .Select(p => p.ValorAcumulado)
            .FirstOrDefault();

        var newVal = lastVal + incremento;
        var pct = Math.Clamp(Math.Round((decimal)newVal / meta.ValorObjetivo * 100m, 2), 0m, 100m);

        _db.ProgresoMeta.Add(new ProgresoMeta
        {
            IdMetaLectura = meta.IdMetaLectura,
            ValorAcumulado = newVal,
            PorcentajeCumplimiento = pct,
            FechaCorte = DateOnly.FromDateTime(_clock.UtcNow),
            Descripcion = $"Avance manual (+{incremento})"
        });

        if (newVal >= meta.ValorObjetivo)
        {
            meta.EstadoMeta = "CUMPLIDA";
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Progreso actualizado: {newVal}/{meta.ValorObjetivo} ({pct:0.##}%).");
    }

    public async Task<ServiceResult> CloseMetaAsync(
        long userId,
        long idMetaLectura,
        string estadoFinal,
        CancellationToken cancellationToken = default)
    {
        var meta = await _db.MetaLectura
            .FirstOrDefaultAsync(m => m.IdMetaLectura == idMetaLectura && m.IdUsuario == userId, cancellationToken);
        if (meta is null)
        {
            return new ServiceResult(false, "Meta no encontrada.");
        }

        var state = string.IsNullOrWhiteSpace(estadoFinal) ? "CUMPLIDA" : estadoFinal.Trim().ToUpperInvariant();
        if (state is not ("CUMPLIDA" or "VENCIDA" or "CANCELADA"))
        {
            return new ServiceResult(false, "Estado de cierre inválido.");
        }

        meta.EstadoMeta = state;
        await _db.SaveChangesAsync(cancellationToken);
        return new ServiceResult(true, $"Meta '{meta.TituloMeta}' cerrada como {state}.");
    }

    public async Task<ServiceResult> CreateHabitoAsync(
        long userId,
        CreateHabitoViewModel model,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow);
        var habito = new HabitoLectura
        {
            IdUsuario = userId,
            NombreHabito = model.NombreHabito.Trim(),
            MinutosObjetivoDiario = model.MinutosObjetivoDiario,
            FechaInicio = today,
            ActivoHabito = true
        };
        _db.HabitoLectura.Add(habito);
        await _db.SaveChangesAsync(cancellationToken);

        _db.HabitoProgramacion.Add(new HabitoProgramacion
        {
            IdHabitoLectura = habito.IdHabitoLectura,
            DiaSemana = Math.Clamp(model.DiaSemana, 1, 7),
            HoraProgramada = model.HoraProgramada,
            Descripcion = "Horario inicial programado"
        });
        await _db.SaveChangesAsync(cancellationToken);

        return new ServiceResult(true, $"Hábito '{habito.NombreHabito}' ({habito.MinutosObjetivoDiario} min/día) creado.", habito.IdHabitoLectura);
    }

    public async Task<ServiceResult> LogHabitAsync(
        long userId,
        long idHabitoLectura,
        int minutosRegistrados,
        DateOnly? fecha,
        CancellationToken cancellationToken = default)
    {
        if (minutosRegistrados < 0)
        {
            return new ServiceResult(false, "Los minutos registrados no pueden ser negativos.");
        }

        var habito = await _db.HabitoLectura
            .FirstOrDefaultAsync(h => h.IdHabitoLectura == idHabitoLectura && h.IdUsuario == userId, cancellationToken);
        if (habito is null)
        {
            return new ServiceResult(false, "Hábito no encontrado.");
        }

        var targetDate = fecha ?? DateOnly.FromDateTime(_clock.UtcNow);
        var reg = await _db.RegistroHabito
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.IdHabitoLectura == idHabitoLectura && r.FechaCumplimiento == targetDate, cancellationToken);

        var wasMet = reg is not null && reg.Estatus == "ACTIVO" && reg.Cumplido;
        if (reg is null)
        {
            reg = new RegistroHabito
            {
                IdHabitoLectura = idHabitoLectura,
                FechaCumplimiento = targetDate,
                MinutosRegistrados = minutosRegistrados,
                Cumplido = minutosRegistrados >= habito.MinutosObjetivoDiario
            };
            _db.RegistroHabito.Add(reg);
        }
        else if (reg.Estatus != "ACTIVO")
        {
            reg.Estatus = "ACTIVO";
            reg.EliminadoPor = null;
            reg.FechaEliminacion = null;
            reg.IdSesionLectura = null;
            reg.MinutosRegistrados = minutosRegistrados;
            reg.Cumplido = minutosRegistrados >= habito.MinutosObjetivoDiario;
        }
        else
        {
            reg.MinutosRegistrados += minutosRegistrados;
            if (reg.MinutosRegistrados >= habito.MinutosObjetivoDiario)
            {
                reg.Cumplido = true;
            }
        }

        var activeStreak = await _db.RachaLectura
            .Where(r => r.IdHabitoLectura == idHabitoLectura && r.EsRachaActual)
            .OrderByDescending(r => r.FechaInicioRacha)
            .FirstOrDefaultAsync(cancellationToken);

        if (!wasMet && reg.Cumplido)
        {
            if (activeStreak is not null && activeStreak.FechaFinRacha == targetDate.AddDays(-1))
            {
                activeStreak.DiasConsecutivos += 1;
                activeStreak.FechaFinRacha = targetDate;
            }
            else if (activeStreak is not null && activeStreak.FechaFinRacha == targetDate)
            {
                // Ya contabilizado ese día
            }
            else
            {
                if (activeStreak is not null)
                {
                    activeStreak.EsRachaActual = false;
                }
                activeStreak = new RachaLectura
                {
                    IdHabitoLectura = idHabitoLectura,
                    FechaInicioRacha = targetDate,
                    FechaFinRacha = targetDate,
                    DiasConsecutivos = 1,
                    EsRachaActual = true
                };
                _db.RachaLectura.Add(activeStreak);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        var streakDays = activeStreak?.DiasConsecutivos ?? 0;
        return new ServiceResult(true, $"Registro del día {targetDate:yyyy-MM-dd}: {reg.MinutosRegistrados} min ({(reg.Cumplido ? "cumplido" : "en progreso")}), racha: {streakDays} día(s).");
    }

    private static string DayName(int day) => day switch
    {
        1 => "Lun",
        2 => "Mar",
        3 => "Mié",
        4 => "Jue",
        5 => "Vie",
        6 => "Sáb",
        7 => "Dom",
        _ => $"Día {day}"
    };
}
