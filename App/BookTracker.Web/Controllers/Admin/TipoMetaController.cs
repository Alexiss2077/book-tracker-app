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
    [Authorize(Policy = "Permiso:HAB_GESTION_METAS")]
    public class TipoMetaController : Controller
    {
        private readonly BookTrackerContext _context;

        public TipoMetaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: TipoMeta
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.TipoMeta;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdTipoMeta)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: TipoMeta/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoMeta = await _context.TipoMeta
                .FirstOrDefaultAsync(m => m.IdTipoMeta == id);
            if (tipoMeta == null)
            {
                return NotFound();
            }

            return View(tipoMeta);
        }

        // GET: TipoMeta/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: TipoMeta/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTipoMeta,CodigoTipo,NombreTipo,UnidadMedida,Descripcion")] TipoMeta tipoMeta)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(tipoMeta);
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
            return View(tipoMeta);
        }

        // GET: TipoMeta/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoMeta = await _context.TipoMeta.FindAsync(id);
            if (tipoMeta == null)
            {
                return NotFound();
            }
            return View(tipoMeta);
        }

        // POST: TipoMeta/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdTipoMeta,CodigoTipo,NombreTipo,UnidadMedida,Descripcion")] TipoMeta tipoMeta)
        {
            if (id != tipoMeta.IdTipoMeta)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tipoMeta);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TipoMetaExists(tipoMeta.IdTipoMeta))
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
            return View(tipoMeta);
        }

        // GET: TipoMeta/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoMeta = await _context.TipoMeta
                .FirstOrDefaultAsync(m => m.IdTipoMeta == id);
            if (tipoMeta == null)
            {
                return NotFound();
            }

            return View(tipoMeta);
        }

        // POST: TipoMeta/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var tipoMeta = await _context.TipoMeta.FindAsync(id);
            if (tipoMeta != null)
            {
                _context.TipoMeta.Remove(tipoMeta);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TipoMetaExists(long id)
        {
            return _context.TipoMeta.Any(e => e.IdTipoMeta == id);
        }
    }
}
