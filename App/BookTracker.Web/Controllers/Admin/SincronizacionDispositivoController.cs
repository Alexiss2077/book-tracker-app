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
    public class SincronizacionDispositivoController : Controller
    {
        private readonly BookTrackerContext _context;

        public SincronizacionDispositivoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: SincronizacionDispositivo
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.SincronizacionDispositivo.Include(s => s.IdDispositivoUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdSincronizacionDispositivo)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: SincronizacionDispositivo/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var sincronizacionDispositivo = await _context.SincronizacionDispositivo
                .Include(s => s.IdDispositivoUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdSincronizacionDispositivo == id);
            if (sincronizacionDispositivo == null)
            {
                return NotFound();
            }

            return View(sincronizacionDispositivo);
        }

        // GET: SincronizacionDispositivo/Create
        public IActionResult Create()
        {
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo");
            return View();
        }

        // POST: SincronizacionDispositivo/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdSincronizacionDispositivo,IdDispositivoUsuario,TipoSincronizacion,RegistrosSincronizados,ResultadoSync,FechaSincronizacion,Descripcion")] SincronizacionDispositivo sincronizacionDispositivo)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(sincronizacionDispositivo);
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
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo", sincronizacionDispositivo.IdDispositivoUsuario);
            return View(sincronizacionDispositivo);
        }

        // GET: SincronizacionDispositivo/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var sincronizacionDispositivo = await _context.SincronizacionDispositivo.FindAsync(id);
            if (sincronizacionDispositivo == null)
            {
                return NotFound();
            }
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo", sincronizacionDispositivo.IdDispositivoUsuario);
            return View(sincronizacionDispositivo);
        }

        // POST: SincronizacionDispositivo/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdSincronizacionDispositivo,IdDispositivoUsuario,TipoSincronizacion,RegistrosSincronizados,ResultadoSync,FechaSincronizacion,Descripcion")] SincronizacionDispositivo sincronizacionDispositivo)
        {
            if (id != sincronizacionDispositivo.IdSincronizacionDispositivo)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(sincronizacionDispositivo);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SincronizacionDispositivoExists(sincronizacionDispositivo.IdSincronizacionDispositivo))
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
            ViewData["IdDispositivoUsuario"] = new SelectList(_context.DispositivoUsuario, "IdDispositivoUsuario", "NombreDispositivo", sincronizacionDispositivo.IdDispositivoUsuario);
            return View(sincronizacionDispositivo);
        }

        // GET: SincronizacionDispositivo/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var sincronizacionDispositivo = await _context.SincronizacionDispositivo
                .Include(s => s.IdDispositivoUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdSincronizacionDispositivo == id);
            if (sincronizacionDispositivo == null)
            {
                return NotFound();
            }

            return View(sincronizacionDispositivo);
        }

        // POST: SincronizacionDispositivo/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var sincronizacionDispositivo = await _context.SincronizacionDispositivo.FindAsync(id);
            if (sincronizacionDispositivo != null)
            {
                _context.SincronizacionDispositivo.Remove(sincronizacionDispositivo);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SincronizacionDispositivoExists(long id)
        {
            return _context.SincronizacionDispositivo.Any(e => e.IdSincronizacionDispositivo == id);
        }
    }
}
