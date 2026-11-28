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
using BookTracker.Web.Infrastructure;

namespace BookTracker.Web.Controllers_Admin
{
    [Authorize(Policy = "Permiso:COM_PUBLICAR_RESENA")]
    public class CalificacionCriterioController : Controller
    {
        private readonly BookTrackerContext _context;

        public CalificacionCriterioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: CalificacionCriterio
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.CalificacionCriterio.Include(c => c.IdCalificacionNavigation).Include(c => c.IdCriterioCalificacionNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdCalificacionCriterio)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: CalificacionCriterio/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var calificacionCriterio = await _context.CalificacionCriterio
                .Include(c => c.IdCalificacionNavigation)
                .Include(c => c.IdCriterioCalificacionNavigation)
                .FirstOrDefaultAsync(m => m.IdCalificacionCriterio == id);
            if (calificacionCriterio == null)
            {
                return NotFound();
            }

            return View(calificacionCriterio);
        }

        // GET: CalificacionCriterio/Create
        public IActionResult Create()
        {
            ViewData["IdCalificacion"] = new SelectList(_context.Calificacion, "IdCalificacion", "Descripcion");
            ViewData["IdCriterioCalificacion"] = new SelectList(_context.CriterioCalificacion, "IdCriterioCalificacion", "NombreCriterio");
            return View();
        }

        // POST: CalificacionCriterio/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdCalificacionCriterio,IdCalificacion,IdCriterioCalificacion,PuntajeCriterio,Descripcion")] CalificacionCriterio calificacionCriterio)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(calificacionCriterio);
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
            ViewData["IdCalificacion"] = new SelectList(_context.Calificacion, "IdCalificacion", "Descripcion", calificacionCriterio.IdCalificacion);
            ViewData["IdCriterioCalificacion"] = new SelectList(_context.CriterioCalificacion, "IdCriterioCalificacion", "NombreCriterio", calificacionCriterio.IdCriterioCalificacion);
            return View(calificacionCriterio);
        }

        // GET: CalificacionCriterio/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var calificacionCriterio = await _context.CalificacionCriterio.FindAsync(id);
            if (calificacionCriterio == null)
            {
                return NotFound();
            }
            ViewData["IdCalificacion"] = new SelectList(_context.Calificacion, "IdCalificacion", "Descripcion", calificacionCriterio.IdCalificacion);
            ViewData["IdCriterioCalificacion"] = new SelectList(_context.CriterioCalificacion, "IdCriterioCalificacion", "NombreCriterio", calificacionCriterio.IdCriterioCalificacion);
            return View(calificacionCriterio);
        }

        // POST: CalificacionCriterio/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdCalificacionCriterio,IdCalificacion,IdCriterioCalificacion,PuntajeCriterio,Descripcion")] CalificacionCriterio calificacionCriterio)
        {
            if (id != calificacionCriterio.IdCalificacionCriterio)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(calificacionCriterio);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CalificacionCriterioExists(calificacionCriterio.IdCalificacionCriterio))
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
            ViewData["IdCalificacion"] = new SelectList(_context.Calificacion, "IdCalificacion", "Descripcion", calificacionCriterio.IdCalificacion);
            ViewData["IdCriterioCalificacion"] = new SelectList(_context.CriterioCalificacion, "IdCriterioCalificacion", "NombreCriterio", calificacionCriterio.IdCriterioCalificacion);
            return View(calificacionCriterio);
        }

        // GET: CalificacionCriterio/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var calificacionCriterio = await _context.CalificacionCriterio
                .Include(c => c.IdCalificacionNavigation)
                .Include(c => c.IdCriterioCalificacionNavigation)
                .FirstOrDefaultAsync(m => m.IdCalificacionCriterio == id);
            if (calificacionCriterio == null)
            {
                return NotFound();
            }

            return View(calificacionCriterio);
        }

        // POST: CalificacionCriterio/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var calificacionCriterio = await _context.CalificacionCriterio.FindAsync(id);
            if (calificacionCriterio != null)
            {
                _context.CalificacionCriterio.Remove(calificacionCriterio);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CalificacionCriterioExists(long id)
        {
            return _context.CalificacionCriterio.Any(e => e.IdCalificacionCriterio == id);
        }
    }
}
