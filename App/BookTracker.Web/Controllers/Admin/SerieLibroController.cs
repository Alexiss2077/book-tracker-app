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
    [Authorize(Policy = "Permiso:CAT_CREAR_LIBRO")]
    public class SerieLibroController : Controller
    {
        private readonly BookTrackerContext _context;

        public SerieLibroController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: SerieLibro
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.SerieLibro;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdSerieLibro)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: SerieLibro/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var serieLibro = await _context.SerieLibro
                .FirstOrDefaultAsync(m => m.IdSerieLibro == id);
            if (serieLibro == null)
            {
                return NotFound();
            }

            return View(serieLibro);
        }

        // GET: SerieLibro/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: SerieLibro/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdSerieLibro,NombreSerie,TotalVolumenes,Descripcion")] SerieLibro serieLibro)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(serieLibro);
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
            return View(serieLibro);
        }

        // GET: SerieLibro/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var serieLibro = await _context.SerieLibro.FindAsync(id);
            if (serieLibro == null)
            {
                return NotFound();
            }
            return View(serieLibro);
        }

        // POST: SerieLibro/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdSerieLibro,NombreSerie,TotalVolumenes,Descripcion")] SerieLibro serieLibro)
        {
            if (id != serieLibro.IdSerieLibro)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(serieLibro);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SerieLibroExists(serieLibro.IdSerieLibro))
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
            return View(serieLibro);
        }

        // GET: SerieLibro/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var serieLibro = await _context.SerieLibro
                .FirstOrDefaultAsync(m => m.IdSerieLibro == id);
            if (serieLibro == null)
            {
                return NotFound();
            }

            return View(serieLibro);
        }

        // POST: SerieLibro/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var serieLibro = await _context.SerieLibro.FindAsync(id);
            if (serieLibro != null)
            {
                _context.SerieLibro.Remove(serieLibro);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SerieLibroExists(long id)
        {
            return _context.SerieLibro.Any(e => e.IdSerieLibro == id);
        }
    }
}
