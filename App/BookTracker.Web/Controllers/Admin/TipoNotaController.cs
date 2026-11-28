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
    public class TipoNotaController : Controller
    {
        private readonly BookTrackerContext _context;

        public TipoNotaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: TipoNota
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.TipoNota;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdTipoNota)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: TipoNota/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoNota = await _context.TipoNota
                .FirstOrDefaultAsync(m => m.IdTipoNota == id);
            if (tipoNota == null)
            {
                return NotFound();
            }

            return View(tipoNota);
        }

        // GET: TipoNota/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: TipoNota/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTipoNota,CodigoTipo,NombreTipo,Descripcion")] TipoNota tipoNota)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(tipoNota);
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
            return View(tipoNota);
        }

        // GET: TipoNota/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoNota = await _context.TipoNota.FindAsync(id);
            if (tipoNota == null)
            {
                return NotFound();
            }
            return View(tipoNota);
        }

        // POST: TipoNota/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdTipoNota,CodigoTipo,NombreTipo,Descripcion")] TipoNota tipoNota)
        {
            if (id != tipoNota.IdTipoNota)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tipoNota);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TipoNotaExists(tipoNota.IdTipoNota))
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
            return View(tipoNota);
        }

        // GET: TipoNota/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoNota = await _context.TipoNota
                .FirstOrDefaultAsync(m => m.IdTipoNota == id);
            if (tipoNota == null)
            {
                return NotFound();
            }

            return View(tipoNota);
        }

        // POST: TipoNota/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var tipoNota = await _context.TipoNota.FindAsync(id);
            if (tipoNota != null)
            {
                _context.TipoNota.Remove(tipoNota);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TipoNotaExists(long id)
        {
            return _context.TipoNota.Any(e => e.IdTipoNota == id);
        }
    }
}
