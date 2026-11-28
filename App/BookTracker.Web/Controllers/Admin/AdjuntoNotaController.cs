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
    public class AdjuntoNotaController : Controller
    {
        private readonly BookTrackerContext _context;

        public AdjuntoNotaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: AdjuntoNota
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.AdjuntoNota.Include(a => a.IdNotaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdAdjuntoNota)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: AdjuntoNota/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var adjuntoNota = await _context.AdjuntoNota
                .Include(a => a.IdNotaNavigation)
                .FirstOrDefaultAsync(m => m.IdAdjuntoNota == id);
            if (adjuntoNota == null)
            {
                return NotFound();
            }

            return View(adjuntoNota);
        }

        // GET: AdjuntoNota/Create
        public IActionResult Create()
        {
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota");
            return View();
        }

        // POST: AdjuntoNota/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdAdjuntoNota,IdNota,NombreArchivo,TipoMime,RutaArchivo,TamanoBytes,Descripcion")] AdjuntoNota adjuntoNota)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(adjuntoNota);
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
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota", adjuntoNota.IdNota);
            return View(adjuntoNota);
        }

        // GET: AdjuntoNota/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var adjuntoNota = await _context.AdjuntoNota.FindAsync(id);
            if (adjuntoNota == null)
            {
                return NotFound();
            }
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota", adjuntoNota.IdNota);
            return View(adjuntoNota);
        }

        // POST: AdjuntoNota/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdAdjuntoNota,IdNota,NombreArchivo,TipoMime,RutaArchivo,TamanoBytes,Descripcion")] AdjuntoNota adjuntoNota)
        {
            if (id != adjuntoNota.IdAdjuntoNota)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(adjuntoNota);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AdjuntoNotaExists(adjuntoNota.IdAdjuntoNota))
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
            ViewData["IdNota"] = new SelectList(_context.Nota, "IdNota", "TituloNota", adjuntoNota.IdNota);
            return View(adjuntoNota);
        }

        // GET: AdjuntoNota/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var adjuntoNota = await _context.AdjuntoNota
                .Include(a => a.IdNotaNavigation)
                .FirstOrDefaultAsync(m => m.IdAdjuntoNota == id);
            if (adjuntoNota == null)
            {
                return NotFound();
            }

            return View(adjuntoNota);
        }

        // POST: AdjuntoNota/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var adjuntoNota = await _context.AdjuntoNota.FindAsync(id);
            if (adjuntoNota != null)
            {
                _context.AdjuntoNota.Remove(adjuntoNota);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AdjuntoNotaExists(long id)
        {
            return _context.AdjuntoNota.Any(e => e.IdAdjuntoNota == id);
        }
    }
}
