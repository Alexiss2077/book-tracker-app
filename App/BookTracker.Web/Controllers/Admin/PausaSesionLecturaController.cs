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
    [Authorize(Policy = "Permiso:LEC_REGISTRAR_SESION")]
    public class PausaSesionLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public PausaSesionLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: PausaSesionLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.PausaSesionLectura.Include(p => p.IdSesionLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdPausaSesionLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: PausaSesionLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pausaSesionLectura = await _context.PausaSesionLectura
                .Include(p => p.IdSesionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdPausaSesionLectura == id);
            if (pausaSesionLectura == null)
            {
                return NotFound();
            }

            return View(pausaSesionLectura);
        }

        // GET: PausaSesionLectura/Create
        public IActionResult Create()
        {
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion");
            return View();
        }

        // POST: PausaSesionLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPausaSesionLectura,IdSesionLectura,HoraInicioPausa,HoraFinPausa,SegundosPausa,Descripcion")] PausaSesionLectura pausaSesionLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(pausaSesionLectura);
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
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", pausaSesionLectura.IdSesionLectura);
            return View(pausaSesionLectura);
        }

        // GET: PausaSesionLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pausaSesionLectura = await _context.PausaSesionLectura.FindAsync(id);
            if (pausaSesionLectura == null)
            {
                return NotFound();
            }
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", pausaSesionLectura.IdSesionLectura);
            return View(pausaSesionLectura);
        }

        // POST: PausaSesionLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdPausaSesionLectura,IdSesionLectura,HoraInicioPausa,HoraFinPausa,SegundosPausa,Descripcion")] PausaSesionLectura pausaSesionLectura)
        {
            if (id != pausaSesionLectura.IdPausaSesionLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(pausaSesionLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PausaSesionLecturaExists(pausaSesionLectura.IdPausaSesionLectura))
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
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", pausaSesionLectura.IdSesionLectura);
            return View(pausaSesionLectura);
        }

        // GET: PausaSesionLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pausaSesionLectura = await _context.PausaSesionLectura
                .Include(p => p.IdSesionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdPausaSesionLectura == id);
            if (pausaSesionLectura == null)
            {
                return NotFound();
            }

            return View(pausaSesionLectura);
        }

        // POST: PausaSesionLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var pausaSesionLectura = await _context.PausaSesionLectura.FindAsync(id);
            if (pausaSesionLectura != null)
            {
                _context.PausaSesionLectura.Remove(pausaSesionLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PausaSesionLecturaExists(long id)
        {
            return _context.PausaSesionLectura.Any(e => e.IdPausaSesionLectura == id);
        }
    }
}
