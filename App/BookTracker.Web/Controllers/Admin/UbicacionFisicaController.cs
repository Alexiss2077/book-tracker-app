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
    [Authorize(Policy = "Permiso:BIB_GESTION_COPIAS")]
    public class UbicacionFisicaController : Controller
    {
        private readonly BookTrackerContext _context;

        public UbicacionFisicaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: UbicacionFisica
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.UbicacionFisica.Include(u => u.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdUbicacionFisica)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: UbicacionFisica/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ubicacionFisica = await _context.UbicacionFisica
                .Include(u => u.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdUbicacionFisica == id);
            if (ubicacionFisica == null)
            {
                return NotFound();
            }

            return View(ubicacionFisica);
        }

        // GET: UbicacionFisica/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: UbicacionFisica/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdUbicacionFisica,IdUsuario,NombreUbicacion,ReferenciaEspacio,Descripcion")] UbicacionFisica ubicacionFisica)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(ubicacionFisica);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", ubicacionFisica.IdUsuario);
            return View(ubicacionFisica);
        }

        // GET: UbicacionFisica/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ubicacionFisica = await _context.UbicacionFisica.FindAsync(id);
            if (ubicacionFisica == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", ubicacionFisica.IdUsuario);
            return View(ubicacionFisica);
        }

        // POST: UbicacionFisica/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdUbicacionFisica,IdUsuario,NombreUbicacion,ReferenciaEspacio,Descripcion")] UbicacionFisica ubicacionFisica)
        {
            if (id != ubicacionFisica.IdUbicacionFisica)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ubicacionFisica);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UbicacionFisicaExists(ubicacionFisica.IdUbicacionFisica))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", ubicacionFisica.IdUsuario);
            return View(ubicacionFisica);
        }

        // GET: UbicacionFisica/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ubicacionFisica = await _context.UbicacionFisica
                .Include(u => u.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdUbicacionFisica == id);
            if (ubicacionFisica == null)
            {
                return NotFound();
            }

            return View(ubicacionFisica);
        }

        // POST: UbicacionFisica/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var ubicacionFisica = await _context.UbicacionFisica.FindAsync(id);
            if (ubicacionFisica != null)
            {
                _context.UbicacionFisica.Remove(ubicacionFisica);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool UbicacionFisicaExists(long id)
        {
            return _context.UbicacionFisica.Any(e => e.IdUbicacionFisica == id);
        }
    }
}
