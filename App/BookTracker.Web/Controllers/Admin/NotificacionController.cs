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
    public class NotificacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public NotificacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: Notificacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.Notificacion.Include(n => n.IdCanalNotificacionNavigation).Include(n => n.IdTipoEventoNotificacionNavigation).Include(n => n.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdNotificacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: Notificacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var notificacion = await _context.Notificacion
                .Include(n => n.IdCanalNotificacionNavigation)
                .Include(n => n.IdTipoEventoNotificacionNavigation)
                .Include(n => n.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdNotificacion == id);
            if (notificacion == null)
            {
                return NotFound();
            }

            return View(notificacion);
        }

        // GET: Notificacion/Create
        public IActionResult Create()
        {
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal");
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: Notificacion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdNotificacion,IdUsuario,IdTipoEventoNotificacion,IdCanalNotificacion,Titulo,Mensaje,Leida,FechaEnvio,FechaLectura,Descripcion")] Notificacion notificacion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(notificacion);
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
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", notificacion.IdCanalNotificacion);
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento", notificacion.IdTipoEventoNotificacion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", notificacion.IdUsuario);
            return View(notificacion);
        }

        // GET: Notificacion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var notificacion = await _context.Notificacion.FindAsync(id);
            if (notificacion == null)
            {
                return NotFound();
            }
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", notificacion.IdCanalNotificacion);
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento", notificacion.IdTipoEventoNotificacion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", notificacion.IdUsuario);
            return View(notificacion);
        }

        // POST: Notificacion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdNotificacion,IdUsuario,IdTipoEventoNotificacion,IdCanalNotificacion,Titulo,Mensaje,Leida,FechaEnvio,FechaLectura,Descripcion")] Notificacion notificacion)
        {
            if (id != notificacion.IdNotificacion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(notificacion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NotificacionExists(notificacion.IdNotificacion))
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
            ViewData["IdCanalNotificacion"] = new SelectList(_context.CanalNotificacion, "IdCanalNotificacion", "NombreCanal", notificacion.IdCanalNotificacion);
            ViewData["IdTipoEventoNotificacion"] = new SelectList(_context.TipoEventoNotificacion, "IdTipoEventoNotificacion", "NombreEvento", notificacion.IdTipoEventoNotificacion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", notificacion.IdUsuario);
            return View(notificacion);
        }

        // GET: Notificacion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var notificacion = await _context.Notificacion
                .Include(n => n.IdCanalNotificacionNavigation)
                .Include(n => n.IdTipoEventoNotificacionNavigation)
                .Include(n => n.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdNotificacion == id);
            if (notificacion == null)
            {
                return NotFound();
            }

            return View(notificacion);
        }

        // POST: Notificacion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var notificacion = await _context.Notificacion.FindAsync(id);
            if (notificacion != null)
            {
                _context.Notificacion.Remove(notificacion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool NotificacionExists(long id)
        {
            return _context.Notificacion.Any(e => e.IdNotificacion == id);
        }
    }
}
