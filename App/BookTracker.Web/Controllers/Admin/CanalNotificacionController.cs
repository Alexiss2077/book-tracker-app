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
    public class CanalNotificacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public CanalNotificacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: CanalNotificacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.CanalNotificacion;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdCanalNotificacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: CanalNotificacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var canalNotificacion = await _context.CanalNotificacion
                .FirstOrDefaultAsync(m => m.IdCanalNotificacion == id);
            if (canalNotificacion == null)
            {
                return NotFound();
            }

            return View(canalNotificacion);
        }

        // GET: CanalNotificacion/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: CanalNotificacion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdCanalNotificacion,CodigoCanal,NombreCanal,Descripcion")] CanalNotificacion canalNotificacion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(canalNotificacion);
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
            return View(canalNotificacion);
        }

        // GET: CanalNotificacion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var canalNotificacion = await _context.CanalNotificacion.FindAsync(id);
            if (canalNotificacion == null)
            {
                return NotFound();
            }
            return View(canalNotificacion);
        }

        // POST: CanalNotificacion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdCanalNotificacion,CodigoCanal,NombreCanal,Descripcion")] CanalNotificacion canalNotificacion)
        {
            if (id != canalNotificacion.IdCanalNotificacion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(canalNotificacion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CanalNotificacionExists(canalNotificacion.IdCanalNotificacion))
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
            return View(canalNotificacion);
        }

        // GET: CanalNotificacion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var canalNotificacion = await _context.CanalNotificacion
                .FirstOrDefaultAsync(m => m.IdCanalNotificacion == id);
            if (canalNotificacion == null)
            {
                return NotFound();
            }

            return View(canalNotificacion);
        }

        // POST: CanalNotificacion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var canalNotificacion = await _context.CanalNotificacion.FindAsync(id);
            if (canalNotificacion != null)
            {
                _context.CanalNotificacion.Remove(canalNotificacion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CanalNotificacionExists(long id)
        {
            return _context.CanalNotificacion.Any(e => e.IdCanalNotificacion == id);
        }
    }
}
