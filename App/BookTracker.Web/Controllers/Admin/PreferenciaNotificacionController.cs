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
    public class PreferenciaNotificacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public PreferenciaNotificacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: PreferenciaNotificacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.PreferenciaNotificacion.Include(p => p.IdCanalNotificacionNavigation).Include(p => p.IdTipoEventoNotificacionNavigation).Include(p => p.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdPreferenciaNotificacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: PreferenciaNotificacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var preferenciaNotificacion = await _context.PreferenciaNotificacion
                .Include(p => p.IdCanalNotificacionNavigation)
                .Include(p => p.IdTipoEventoNotificacionNavigation)
                .Include(p => p.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdPreferenciaNotificacion == id);
            if (preferenciaNotificacion == null)
            {
                return NotFound();
            }

            return View(preferenciaNotificacion);
        }

        // GET: PreferenciaNotificacion/Create
        public IActionResult Create()
        {
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal");
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: PreferenciaNotificacion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPreferenciaNotificacion,IdUsuario,IdCanalNotificacion,IdTipoEventoNotificacion,Habilitado,Descripcion")] PreferenciaNotificacion preferenciaNotificacion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(preferenciaNotificacion);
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
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", preferenciaNotificacion.IdCanalNotificacion);
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento", preferenciaNotificacion.IdTipoEventoNotificacion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", preferenciaNotificacion.IdUsuario);
            return View(preferenciaNotificacion);
        }

        // GET: PreferenciaNotificacion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var preferenciaNotificacion = await _context.PreferenciaNotificacion.FindAsync(id);
            if (preferenciaNotificacion == null)
            {
                return NotFound();
            }
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", preferenciaNotificacion.IdCanalNotificacion);
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento", preferenciaNotificacion.IdTipoEventoNotificacion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", preferenciaNotificacion.IdUsuario);
            return View(preferenciaNotificacion);
        }

        // POST: PreferenciaNotificacion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdPreferenciaNotificacion,IdUsuario,IdCanalNotificacion,IdTipoEventoNotificacion,Habilitado,Descripcion")] PreferenciaNotificacion preferenciaNotificacion)
        {
            if (id != preferenciaNotificacion.IdPreferenciaNotificacion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(preferenciaNotificacion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PreferenciaNotificacionExists(preferenciaNotificacion.IdPreferenciaNotificacion))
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
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", preferenciaNotificacion.IdCanalNotificacion);
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento", preferenciaNotificacion.IdTipoEventoNotificacion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", preferenciaNotificacion.IdUsuario);
            return View(preferenciaNotificacion);
        }

        // GET: PreferenciaNotificacion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var preferenciaNotificacion = await _context.PreferenciaNotificacion
                .Include(p => p.IdCanalNotificacionNavigation)
                .Include(p => p.IdTipoEventoNotificacionNavigation)
                .Include(p => p.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdPreferenciaNotificacion == id);
            if (preferenciaNotificacion == null)
            {
                return NotFound();
            }

            return View(preferenciaNotificacion);
        }

        // POST: PreferenciaNotificacion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var preferenciaNotificacion = await _context.PreferenciaNotificacion.FindAsync(id);
            if (preferenciaNotificacion != null)
            {
                _context.PreferenciaNotificacion.Remove(preferenciaNotificacion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PreferenciaNotificacionExists(long id)
        {
            return _context.PreferenciaNotificacion.Any(e => e.IdPreferenciaNotificacion == id);
        }
    }
}
