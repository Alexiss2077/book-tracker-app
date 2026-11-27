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

namespace BookTracker.Web.Controllers_Admin
{
    [Authorize(Policy = "Permiso:AUD_CONSULTAR_BITACORA")]
    public class AuditoriaDetalleCambioController : Controller
    {
        private readonly BookTrackerContext _context;

        public AuditoriaDetalleCambioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: AuditoriaDetalleCambio
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.AuditoriaDetalleCambio.Include(a => a.IdAuditoriaTransaccionNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdAuditoriaDetalleCambio)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: AuditoriaDetalleCambio/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var auditoriaDetalleCambio = await _context.AuditoriaDetalleCambio
                .Include(a => a.IdAuditoriaTransaccionNavigation)
                .FirstOrDefaultAsync(m => m.IdAuditoriaDetalleCambio == id);
            if (auditoriaDetalleCambio == null)
            {
                return NotFound();
            }

            return View(auditoriaDetalleCambio);
        }

        // GET: AuditoriaDetalleCambio/Create
        public IActionResult Create()
        {
            ViewData["IdAuditoriaTransaccion"] = new SelectList(_context.AuditoriaTransaccion, "IdAuditoriaTransaccion", "NombreTabla");
            return View();
        }

        // POST: AuditoriaDetalleCambio/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdAuditoriaDetalleCambio,IdAuditoriaTransaccion,NombreColumna,ValorAnterior,ValorNuevo,Descripcion")] AuditoriaDetalleCambio auditoriaDetalleCambio)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(auditoriaDetalleCambio);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdAuditoriaTransaccion"] = new SelectList(_context.AuditoriaTransaccion, "IdAuditoriaTransaccion", "NombreTabla", auditoriaDetalleCambio.IdAuditoriaTransaccion);
            return View(auditoriaDetalleCambio);
        }

        // GET: AuditoriaDetalleCambio/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var auditoriaDetalleCambio = await _context.AuditoriaDetalleCambio.FindAsync(id);
            if (auditoriaDetalleCambio == null)
            {
                return NotFound();
            }
            ViewData["IdAuditoriaTransaccion"] = new SelectList(_context.AuditoriaTransaccion, "IdAuditoriaTransaccion", "NombreTabla", auditoriaDetalleCambio.IdAuditoriaTransaccion);
            return View(auditoriaDetalleCambio);
        }

        // POST: AuditoriaDetalleCambio/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdAuditoriaDetalleCambio,IdAuditoriaTransaccion,NombreColumna,ValorAnterior,ValorNuevo,Descripcion")] AuditoriaDetalleCambio auditoriaDetalleCambio)
        {
            if (id != auditoriaDetalleCambio.IdAuditoriaDetalleCambio)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(auditoriaDetalleCambio);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AuditoriaDetalleCambioExists(auditoriaDetalleCambio.IdAuditoriaDetalleCambio))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdAuditoriaTransaccion"] = new SelectList(_context.AuditoriaTransaccion, "IdAuditoriaTransaccion", "NombreTabla", auditoriaDetalleCambio.IdAuditoriaTransaccion);
            return View(auditoriaDetalleCambio);
        }

        // GET: AuditoriaDetalleCambio/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var auditoriaDetalleCambio = await _context.AuditoriaDetalleCambio
                .Include(a => a.IdAuditoriaTransaccionNavigation)
                .FirstOrDefaultAsync(m => m.IdAuditoriaDetalleCambio == id);
            if (auditoriaDetalleCambio == null)
            {
                return NotFound();
            }

            return View(auditoriaDetalleCambio);
        }

        // POST: AuditoriaDetalleCambio/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var auditoriaDetalleCambio = await _context.AuditoriaDetalleCambio.FindAsync(id);
            if (auditoriaDetalleCambio != null)
            {
                _context.AuditoriaDetalleCambio.Remove(auditoriaDetalleCambio);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AuditoriaDetalleCambioExists(long id)
        {
            return _context.AuditoriaDetalleCambio.Any(e => e.IdAuditoriaDetalleCambio == id);
        }
    }
}
