using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Security;
using BookTracker.Web.Infrastructure;

namespace BookTracker.Web.Controllers_Admin
{
    [Authorize(Policy = "Permiso:LEC_GESTION_NOTAS")]
    public class CitaController : Controller
    {
        private readonly BookTrackerContext _context;

        public CitaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: Cita
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.Cita.Include(c => c.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdCita)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            SensitiveFieldProtector.MaskIfNotOwner(User, items);
            return View(items);
        }

        // GET: Cita/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cita = await _context.Cita
                .Include(c => c.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdCita == id);
            if (cita == null)
            {
                return NotFound();
            }

            SensitiveFieldProtector.MaskIfNotOwner(User, cita);
            return View(cita);
        }

        // GET: Cita/Create
        public IActionResult Create()
        {
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo");
            return View();
        }

        // POST: Cita/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdCita,IdCicloLectura,TextoCita,NumeroPagina,ComentarioPersonal,EsFavorita,Descripcion")] Cita cita)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(cita);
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
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", cita.IdCicloLectura);
            return View(cita);
        }

        // GET: Cita/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cita = await _context.Cita.AsNoTracking().Include(x => x.IdCicloLecturaNavigation).ThenInclude(c => c.IdEjemplarUsuarioNavigation).FirstOrDefaultAsync(x => x.IdCita == id);
            if (cita == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, cita)) return Forbid();
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", cita.IdCicloLectura);
            return View(cita);
        }

        // POST: Cita/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdCita,IdCicloLectura,TextoCita,NumeroPagina,ComentarioPersonal,EsFavorita,Descripcion")] Cita cita)
        {
            if (id != cita.IdCita)
            {
                return NotFound();
            }
            var existingRow = await _context.Cita.AsNoTracking().Include(x => x.IdCicloLecturaNavigation).ThenInclude(c => c.IdEjemplarUsuarioNavigation).FirstOrDefaultAsync(x => x.IdCita == id);
            if (existingRow == null) return NotFound();
            if (!SensitiveFieldProtector.IsOwner(User, existingRow)) return Forbid();
            cita.CreadoPor = existingRow.CreadoPor;
            cita.FechaCreacion = existingRow.FechaCreacion;
            cita.Estatus = existingRow.Estatus;

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(cita);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CitaExists(cita.IdCita))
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
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", cita.IdCicloLectura);
            return View(cita);
        }

        // GET: Cita/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cita = await _context.Cita
                .Include(c => c.IdCicloLecturaNavigation)
                .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdCita == id);
            if (cita == null)
            {
                return NotFound();
            }
            if (!SensitiveFieldProtector.IsOwner(User, cita)) return Forbid();

            return View(cita);
        }

        // POST: Cita/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var cita = await _context.Cita.Include(x => x.IdCicloLecturaNavigation).ThenInclude(c => c.IdEjemplarUsuarioNavigation).FirstOrDefaultAsync(x => x.IdCita == id);
            if (cita != null)
            {
                if (!SensitiveFieldProtector.IsOwner(User, cita)) return Forbid();
                _context.Cita.Remove(cita);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CitaExists(long id)
        {
            return _context.Cita.Any(e => e.IdCita == id);
        }
    }
}
