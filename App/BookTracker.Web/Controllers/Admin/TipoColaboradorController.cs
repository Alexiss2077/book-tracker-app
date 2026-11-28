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
    public class TipoColaboradorController : Controller
    {
        private readonly BookTrackerContext _context;

        public TipoColaboradorController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: TipoColaborador
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.TipoColaborador;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdTipoColaborador)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: TipoColaborador/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoColaborador = await _context.TipoColaborador
                .FirstOrDefaultAsync(m => m.IdTipoColaborador == id);
            if (tipoColaborador == null)
            {
                return NotFound();
            }

            return View(tipoColaborador);
        }

        // GET: TipoColaborador/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: TipoColaborador/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTipoColaborador,CodigoTipo,NombreTipo,Descripcion")] TipoColaborador tipoColaborador)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(tipoColaborador);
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
            return View(tipoColaborador);
        }

        // GET: TipoColaborador/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoColaborador = await _context.TipoColaborador.FindAsync(id);
            if (tipoColaborador == null)
            {
                return NotFound();
            }
            return View(tipoColaborador);
        }

        // POST: TipoColaborador/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdTipoColaborador,CodigoTipo,NombreTipo,Descripcion")] TipoColaborador tipoColaborador)
        {
            if (id != tipoColaborador.IdTipoColaborador)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tipoColaborador);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TipoColaboradorExists(tipoColaborador.IdTipoColaborador))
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
            return View(tipoColaborador);
        }

        // GET: TipoColaborador/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoColaborador = await _context.TipoColaborador
                .FirstOrDefaultAsync(m => m.IdTipoColaborador == id);
            if (tipoColaborador == null)
            {
                return NotFound();
            }

            return View(tipoColaborador);
        }

        // POST: TipoColaborador/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var tipoColaborador = await _context.TipoColaborador.FindAsync(id);
            if (tipoColaborador != null)
            {
                _context.TipoColaborador.Remove(tipoColaborador);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TipoColaboradorExists(long id)
        {
            return _context.TipoColaborador.Any(e => e.IdTipoColaborador == id);
        }
    }
}
