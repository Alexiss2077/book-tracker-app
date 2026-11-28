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
    public class TipoEventoNotificacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public TipoEventoNotificacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: TipoEventoNotificacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.TipoEventoNotificacion;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdTipoEventoNotificacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: TipoEventoNotificacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoEventoNotificacion = await _context.TipoEventoNotificacion
                .FirstOrDefaultAsync(m => m.IdTipoEventoNotificacion == id);
            if (tipoEventoNotificacion == null)
            {
                return NotFound();
            }

            return View(tipoEventoNotificacion);
        }

        // GET: TipoEventoNotificacion/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: TipoEventoNotificacion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTipoEventoNotificacion,CodigoEvento,NombreEvento,Descripcion")] TipoEventoNotificacion tipoEventoNotificacion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(tipoEventoNotificacion);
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
            return View(tipoEventoNotificacion);
        }

        // GET: TipoEventoNotificacion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoEventoNotificacion = await _context.TipoEventoNotificacion.FindAsync(id);
            if (tipoEventoNotificacion == null)
            {
                return NotFound();
            }
            return View(tipoEventoNotificacion);
        }

        // POST: TipoEventoNotificacion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdTipoEventoNotificacion,CodigoEvento,NombreEvento,Descripcion")] TipoEventoNotificacion tipoEventoNotificacion)
        {
            if (id != tipoEventoNotificacion.IdTipoEventoNotificacion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tipoEventoNotificacion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TipoEventoNotificacionExists(tipoEventoNotificacion.IdTipoEventoNotificacion))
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
            return View(tipoEventoNotificacion);
        }

        // GET: TipoEventoNotificacion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tipoEventoNotificacion = await _context.TipoEventoNotificacion
                .FirstOrDefaultAsync(m => m.IdTipoEventoNotificacion == id);
            if (tipoEventoNotificacion == null)
            {
                return NotFound();
            }

            return View(tipoEventoNotificacion);
        }

        // POST: TipoEventoNotificacion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var tipoEventoNotificacion = await _context.TipoEventoNotificacion.FindAsync(id);
            if (tipoEventoNotificacion != null)
            {
                _context.TipoEventoNotificacion.Remove(tipoEventoNotificacion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TipoEventoNotificacionExists(long id)
        {
            return _context.TipoEventoNotificacion.Any(e => e.IdTipoEventoNotificacion == id);
        }
    }
}
