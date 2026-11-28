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
    public class CriterioCalificacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public CriterioCalificacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: CriterioCalificacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.CriterioCalificacion;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdCriterioCalificacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: CriterioCalificacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var criterioCalificacion = await _context.CriterioCalificacion
                .FirstOrDefaultAsync(m => m.IdCriterioCalificacion == id);
            if (criterioCalificacion == null)
            {
                return NotFound();
            }

            return View(criterioCalificacion);
        }

        // GET: CriterioCalificacion/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: CriterioCalificacion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdCriterioCalificacion,CodigoCriterio,NombreCriterio,Descripcion")] CriterioCalificacion criterioCalificacion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(criterioCalificacion);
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
            return View(criterioCalificacion);
        }

        // GET: CriterioCalificacion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var criterioCalificacion = await _context.CriterioCalificacion.FindAsync(id);
            if (criterioCalificacion == null)
            {
                return NotFound();
            }
            return View(criterioCalificacion);
        }

        // POST: CriterioCalificacion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdCriterioCalificacion,CodigoCriterio,NombreCriterio,Descripcion")] CriterioCalificacion criterioCalificacion)
        {
            if (id != criterioCalificacion.IdCriterioCalificacion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(criterioCalificacion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CriterioCalificacionExists(criterioCalificacion.IdCriterioCalificacion))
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
            return View(criterioCalificacion);
        }

        // GET: CriterioCalificacion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var criterioCalificacion = await _context.CriterioCalificacion
                .FirstOrDefaultAsync(m => m.IdCriterioCalificacion == id);
            if (criterioCalificacion == null)
            {
                return NotFound();
            }

            return View(criterioCalificacion);
        }

        // POST: CriterioCalificacion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var criterioCalificacion = await _context.CriterioCalificacion.FindAsync(id);
            if (criterioCalificacion != null)
            {
                _context.CriterioCalificacion.Remove(criterioCalificacion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CriterioCalificacionExists(long id)
        {
            return _context.CriterioCalificacion.Any(e => e.IdCriterioCalificacion == id);
        }
    }
}
