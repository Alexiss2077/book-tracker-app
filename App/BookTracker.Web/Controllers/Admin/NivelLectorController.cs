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
    [Authorize(Policy = "Permiso:GAM_VER_LOGROS")]
    public class NivelLectorController : Controller
    {
        private readonly BookTrackerContext _context;

        public NivelLectorController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: NivelLector
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.NivelLector;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdNivelLector)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: NivelLector/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nivelLector = await _context.NivelLector
                .FirstOrDefaultAsync(m => m.IdNivelLector == id);
            if (nivelLector == null)
            {
                return NotFound();
            }

            return View(nivelLector);
        }

        // GET: NivelLector/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: NivelLector/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdNivelLector,NumeroNivel,NombreNivel,PuntosMinimos,PuntosMaximos,Descripcion")] NivelLector nivelLector)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(nivelLector);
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
            return View(nivelLector);
        }

        // GET: NivelLector/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nivelLector = await _context.NivelLector.FindAsync(id);
            if (nivelLector == null)
            {
                return NotFound();
            }
            return View(nivelLector);
        }

        // POST: NivelLector/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdNivelLector,NumeroNivel,NombreNivel,PuntosMinimos,PuntosMaximos,Descripcion")] NivelLector nivelLector)
        {
            if (id != nivelLector.IdNivelLector)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(nivelLector);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NivelLectorExists(nivelLector.IdNivelLector))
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
            return View(nivelLector);
        }

        // GET: NivelLector/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nivelLector = await _context.NivelLector
                .FirstOrDefaultAsync(m => m.IdNivelLector == id);
            if (nivelLector == null)
            {
                return NotFound();
            }

            return View(nivelLector);
        }

        // POST: NivelLector/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var nivelLector = await _context.NivelLector.FindAsync(id);
            if (nivelLector != null)
            {
                _context.NivelLector.Remove(nivelLector);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool NivelLectorExists(long id)
        {
            return _context.NivelLector.Any(e => e.IdNivelLector == id);
        }
    }
}
