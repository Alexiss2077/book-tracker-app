using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Infrastructure;

namespace BookTracker.Web.Controllers_Admin
{
    [Authorize(Policy = "Permiso:LEC_GESTION_NOTAS")]
    public class NotaController : Controller
    {
        private readonly BookTrackerContext _context;

        public NotaController(BookTrackerContext context)
        {
            _context = context;
        }

        private long? CurrentDbUserId =>
            User.HasClaim(c => c.Type == "bt:session_hash") &&
            long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)
                ? uid
                : null;

        private bool CanAccessNota(Nota nota) =>
            CurrentDbUserId is not long actorId ||
            !nota.EsPrivada ||
            nota.CreadoPor == actorId ||
            nota.IdCicloLecturaNavigation?.IdEjemplarUsuarioNavigation?.IdUsuario == actorId;

        // GET: Nota
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.Nota
                .Include(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .Include(n => n.IdTipoNotaNavigation)
                .AsQueryable();

            // Regla 9 y E4: ningún rol administrativo/soporte ve notas privadas ajenas
            if (CurrentDbUserId is long actorId)
            {
                query = query.Where(n =>
                    !n.EsPrivada ||
                    n.CreadoPor == actorId ||
                    n.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario == actorId);
            }

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdNota)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: Nota/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nota = await _context.Nota
                .Include(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .Include(n => n.IdTipoNotaNavigation)
                .FirstOrDefaultAsync(m => m.IdNota == id);
            if (nota == null)
            {
                return NotFound();
            }

            if (!CanAccessNota(nota))
            {
                return Forbid();
            }

            return View(nota);
        }

        // GET: Nota/Create
        public IActionResult Create()
        {
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo");
            ViewData["IdTipoNota"] = new SelectList(_context.TipoNota, "IdTipoNota", "NombreTipo");
            return View();
        }

        // POST: Nota/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdNota,IdCicloLectura,IdTipoNota,TituloNota,Contenido,NumeroPagina,Capitulo,EsPrivada,Descripcion")] Nota nota)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(nota);
                try
                {
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    // Valor único repetido, regla CHECK o llave foránea: se muestra el motivo en el formulario
                    this.AddDbUpdateError(ex, _context);
                }
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", nota.IdCicloLectura);
            ViewData["IdTipoNota"] = new SelectList(_context.TipoNota, "IdTipoNota", "NombreTipo", nota.IdTipoNota);
            return View(nota);
        }

        // GET: Nota/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nota = await _context.Nota
                .Include(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdNota == id);
            if (nota == null)
            {
                return NotFound();
            }
            if (!CanAccessNota(nota))
            {
                return Forbid();
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", nota.IdCicloLectura);
            ViewData["IdTipoNota"] = new SelectList(_context.TipoNota, "IdTipoNota", "NombreTipo", nota.IdTipoNota);
            return View(nota);
        }

        // POST: Nota/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdNota,IdCicloLectura,IdTipoNota,TituloNota,Contenido,NumeroPagina,Capitulo,EsPrivada,Descripcion")] Nota nota)
        {
            if (id != nota.IdNota)
            {
                return NotFound();
            }

            var existing = await _context.Nota
                .AsNoTracking()
                .Include(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdNota == id);
            if (existing == null)
            {
                return NotFound();
            }
            if (!CanAccessNota(existing))
            {
                return Forbid();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    nota.FechaCreacion = existing.FechaCreacion;
                    nota.CreadoPor = existing.CreadoPor;
                    nota.Estatus = existing.Estatus;
                    _context.Update(nota);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NotaExists(nota.IdNota))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (DbUpdateException ex)
                {
                    this.AddDbUpdateError(ex, _context);
                }
                if (ModelState.IsValid)
                {
                    return RedirectToAction(nameof(Index));
                }
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", nota.IdCicloLectura);
            ViewData["IdTipoNota"] = new SelectList(_context.TipoNota, "IdTipoNota", "NombreTipo", nota.IdTipoNota);
            return View(nota);
        }

        // GET: Nota/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nota = await _context.Nota
                .Include(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .Include(n => n.IdTipoNotaNavigation)
                .FirstOrDefaultAsync(m => m.IdNota == id);
            if (nota == null)
            {
                return NotFound();
            }
            if (!CanAccessNota(nota))
            {
                return Forbid();
            }

            return View(nota);
        }

        // POST: Nota/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var nota = await _context.Nota
                .Include(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdNota == id);
            if (nota != null)
            {
                if (!CanAccessNota(nota))
                {
                    return Forbid();
                }
                _context.Nota.Remove(nota);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool NotaExists(long id)
        {
            return _context.Nota.Any(e => e.IdNota == id);
        }
    }
}
