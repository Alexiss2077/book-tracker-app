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
    [Authorize(Policy = "Permiso:BIB_GESTION_COPIAS")]
    public class FuenteAdquisicionController : Controller
    {
        private readonly BookTrackerContext _context;

        public FuenteAdquisicionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: FuenteAdquisicion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.FuenteAdquisicion;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdFuenteAdquisicion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: FuenteAdquisicion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fuenteAdquisicion = await _context.FuenteAdquisicion
                .FirstOrDefaultAsync(m => m.IdFuenteAdquisicion == id);
            if (fuenteAdquisicion == null)
            {
                return NotFound();
            }

            return View(fuenteAdquisicion);
        }

        // GET: FuenteAdquisicion/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: FuenteAdquisicion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdFuenteAdquisicion,NombreFuente,TipoFuente,UrlSitio,Descripcion")] FuenteAdquisicion fuenteAdquisicion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(fuenteAdquisicion);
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
            return View(fuenteAdquisicion);
        }

        // GET: FuenteAdquisicion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fuenteAdquisicion = await _context.FuenteAdquisicion.FindAsync(id);
            if (fuenteAdquisicion == null)
            {
                return NotFound();
            }
            return View(fuenteAdquisicion);
        }

        // POST: FuenteAdquisicion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdFuenteAdquisicion,NombreFuente,TipoFuente,UrlSitio,Descripcion")] FuenteAdquisicion fuenteAdquisicion)
        {
            if (id != fuenteAdquisicion.IdFuenteAdquisicion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(fuenteAdquisicion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FuenteAdquisicionExists(fuenteAdquisicion.IdFuenteAdquisicion))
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
            return View(fuenteAdquisicion);
        }

        // GET: FuenteAdquisicion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fuenteAdquisicion = await _context.FuenteAdquisicion
                .FirstOrDefaultAsync(m => m.IdFuenteAdquisicion == id);
            if (fuenteAdquisicion == null)
            {
                return NotFound();
            }

            return View(fuenteAdquisicion);
        }

        // POST: FuenteAdquisicion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var fuenteAdquisicion = await _context.FuenteAdquisicion.FindAsync(id);
            if (fuenteAdquisicion != null)
            {
                _context.FuenteAdquisicion.Remove(fuenteAdquisicion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool FuenteAdquisicionExists(long id)
        {
            return _context.FuenteAdquisicion.Any(e => e.IdFuenteAdquisicion == id);
        }
    }
}
