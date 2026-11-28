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
    [Authorize(Policy = "Permiso:ARCO_RESOLVER")]
    public class TipoSolicitudArcoController : Controller
    {
        private readonly BookTrackerContext _context;

        public TipoSolicitudArcoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: TipoSolicitudArco
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.TipoSolicitudArco;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdTipoSolicitudArco)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: TipoSolicitudArco/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoSolicitudArco = await _context.TipoSolicitudArco
                .FirstOrDefaultAsync(m => m.IdTipoSolicitudArco == id);
            if (tipoSolicitudArco == null)
            {
                return NotFound();
            }

            return View(tipoSolicitudArco);
        }

        // GET: TipoSolicitudArco/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: TipoSolicitudArco/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTipoSolicitudArco,CodigoArco,NombreTipo,PlazoDiasHabiles,Descripcion")] TipoSolicitudArco tipoSolicitudArco)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(tipoSolicitudArco);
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
            return View(tipoSolicitudArco);
        }

        // GET: TipoSolicitudArco/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoSolicitudArco = await _context.TipoSolicitudArco.FindAsync(id);
            if (tipoSolicitudArco == null)
            {
                return NotFound();
            }
            return View(tipoSolicitudArco);
        }

        // POST: TipoSolicitudArco/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdTipoSolicitudArco,CodigoArco,NombreTipo,PlazoDiasHabiles,Descripcion")] TipoSolicitudArco tipoSolicitudArco)
        {
            if (id != tipoSolicitudArco.IdTipoSolicitudArco)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tipoSolicitudArco);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TipoSolicitudArcoExists(tipoSolicitudArco.IdTipoSolicitudArco))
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
            return View(tipoSolicitudArco);
        }

        // GET: TipoSolicitudArco/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoSolicitudArco = await _context.TipoSolicitudArco
                .FirstOrDefaultAsync(m => m.IdTipoSolicitudArco == id);
            if (tipoSolicitudArco == null)
            {
                return NotFound();
            }

            return View(tipoSolicitudArco);
        }

        // POST: TipoSolicitudArco/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var tipoSolicitudArco = await _context.TipoSolicitudArco.FindAsync(id);
            if (tipoSolicitudArco != null)
            {
                _context.TipoSolicitudArco.Remove(tipoSolicitudArco);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TipoSolicitudArcoExists(long id)
        {
            return _context.TipoSolicitudArco.Any(e => e.IdTipoSolicitudArco == id);
        }
    }
}
