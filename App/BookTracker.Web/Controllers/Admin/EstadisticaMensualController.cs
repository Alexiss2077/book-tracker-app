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
    [Authorize(Policy = "Permiso:AUD_CONSULTAR_BITACORA")]
    public class EstadisticaMensualController : Controller
    {
        private readonly BookTrackerContext _context;

        public EstadisticaMensualController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: EstadisticaMensual
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.EstadisticaMensual.Include(e => e.IdNivelLectorNavigation).Include(e => e.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdEstadisticaMensual)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: EstadisticaMensual/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadisticaMensual = await _context.EstadisticaMensual
                .Include(e => e.IdNivelLectorNavigation)
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdEstadisticaMensual == id);
            if (estadisticaMensual == null)
            {
                return NotFound();
            }

            return View(estadisticaMensual);
        }

        // GET: EstadisticaMensual/Create
        public IActionResult Create()
        {
            ViewData["IdNivelLector"] = new SelectList(_context.NivelLector, "IdNivelLector", "NombreNivel");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: EstadisticaMensual/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdEstadisticaMensual,IdUsuario,IdNivelLector,Anio,Mes,TotalMinutos,TotalPaginas,LibrosTerminados,Descripcion")] EstadisticaMensual estadisticaMensual)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(estadisticaMensual);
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
            ViewData["IdNivelLector"] = new SelectList(_context.NivelLector, "IdNivelLector", "NombreNivel", estadisticaMensual.IdNivelLector);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", estadisticaMensual.IdUsuario);
            return View(estadisticaMensual);
        }

        // GET: EstadisticaMensual/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadisticaMensual = await _context.EstadisticaMensual.FindAsync(id);
            if (estadisticaMensual == null)
            {
                return NotFound();
            }
            ViewData["IdNivelLector"] = new SelectList(_context.NivelLector, "IdNivelLector", "NombreNivel", estadisticaMensual.IdNivelLector);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", estadisticaMensual.IdUsuario);
            return View(estadisticaMensual);
        }

        // POST: EstadisticaMensual/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdEstadisticaMensual,IdUsuario,IdNivelLector,Anio,Mes,TotalMinutos,TotalPaginas,LibrosTerminados,Descripcion")] EstadisticaMensual estadisticaMensual)
        {
            if (id != estadisticaMensual.IdEstadisticaMensual)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(estadisticaMensual);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EstadisticaMensualExists(estadisticaMensual.IdEstadisticaMensual))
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
            ViewData["IdNivelLector"] = new SelectList(_context.NivelLector, "IdNivelLector", "NombreNivel", estadisticaMensual.IdNivelLector);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", estadisticaMensual.IdUsuario);
            return View(estadisticaMensual);
        }

        // GET: EstadisticaMensual/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadisticaMensual = await _context.EstadisticaMensual
                .Include(e => e.IdNivelLectorNavigation)
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdEstadisticaMensual == id);
            if (estadisticaMensual == null)
            {
                return NotFound();
            }

            return View(estadisticaMensual);
        }

        // POST: EstadisticaMensual/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var estadisticaMensual = await _context.EstadisticaMensual.FindAsync(id);
            if (estadisticaMensual != null)
            {
                _context.EstadisticaMensual.Remove(estadisticaMensual);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EstadisticaMensualExists(long id)
        {
            return _context.EstadisticaMensual.Any(e => e.IdEstadisticaMensual == id);
        }
    }
}
