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
    [Authorize(Policy = "Permiso:LEC_GESTION_NOTAS")]
    public class NotaEtiquetaController : Controller
    {
        private readonly BookTrackerContext _context;

        public NotaEtiquetaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: NotaEtiqueta
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.NotaEtiqueta.Include(n => n.IdEtiquetaNavigation).Include(n => n.IdNotaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdNotaEtiqueta)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: NotaEtiqueta/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var notaEtiqueta = await _context.NotaEtiqueta
                .Include(n => n.IdEtiquetaNavigation)
                .Include(n => n.IdNotaNavigation)
                .FirstOrDefaultAsync(m => m.IdNotaEtiqueta == id);
            if (notaEtiqueta == null)
            {
                return NotFound();
            }

            return View(notaEtiqueta);
        }

        // GET: NotaEtiqueta/Create
        public IActionResult Create()
        {
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta");
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota");
            return View();
        }

        // POST: NotaEtiqueta/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdNotaEtiqueta,IdNota,IdEtiqueta,Descripcion")] NotaEtiqueta notaEtiqueta)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(notaEtiqueta);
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
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta", notaEtiqueta.IdEtiqueta);
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota", notaEtiqueta.IdNota);
            return View(notaEtiqueta);
        }

        // GET: NotaEtiqueta/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var notaEtiqueta = await _context.NotaEtiqueta.FindAsync(id);
            if (notaEtiqueta == null)
            {
                return NotFound();
            }
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta", notaEtiqueta.IdEtiqueta);
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota", notaEtiqueta.IdNota);
            return View(notaEtiqueta);
        }

        // POST: NotaEtiqueta/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdNotaEtiqueta,IdNota,IdEtiqueta,Descripcion")] NotaEtiqueta notaEtiqueta)
        {
            if (id != notaEtiqueta.IdNotaEtiqueta)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(notaEtiqueta);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NotaEtiquetaExists(notaEtiqueta.IdNotaEtiqueta))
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
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta", notaEtiqueta.IdEtiqueta);
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota", notaEtiqueta.IdNota);
            return View(notaEtiqueta);
        }

        // GET: NotaEtiqueta/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var notaEtiqueta = await _context.NotaEtiqueta
                .Include(n => n.IdEtiquetaNavigation)
                .Include(n => n.IdNotaNavigation)
                .FirstOrDefaultAsync(m => m.IdNotaEtiqueta == id);
            if (notaEtiqueta == null)
            {
                return NotFound();
            }

            return View(notaEtiqueta);
        }

        // POST: NotaEtiqueta/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var notaEtiqueta = await _context.NotaEtiqueta.FindAsync(id);
            if (notaEtiqueta != null)
            {
                _context.NotaEtiqueta.Remove(notaEtiqueta);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool NotaEtiquetaExists(long id)
        {
            return _context.NotaEtiqueta.Any(e => e.IdNotaEtiqueta == id);
        }
    }
}
