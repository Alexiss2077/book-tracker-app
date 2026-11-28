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
    public class CopiaFisicaController : Controller
    {
        private readonly BookTrackerContext _context;

        public CopiaFisicaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: CopiaFisica
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.CopiaFisica.Include(c => c.IdEjemplarUsuarioNavigation).Include(c => c.IdUbicacionFisicaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdCopiaFisica)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: CopiaFisica/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var copiaFisica = await _context.CopiaFisica
                .Include(c => c.IdEjemplarUsuarioNavigation)
                .Include(c => c.IdUbicacionFisicaNavigation)
                .FirstOrDefaultAsync(m => m.IdCopiaFisica == id);
            if (copiaFisica == null)
            {
                return NotFound();
            }

            return View(copiaFisica);
        }

        // GET: CopiaFisica/Create
        public IActionResult Create()
        {
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            ViewData["IdUbicacionFisica"] = new SelectList(_context.UbicacionFisica, "IdUbicacionFisica", "NombreUbicacion");
            return View();
        }

        // POST: CopiaFisica/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdCopiaFisica,IdEjemplarUsuario,IdUbicacionFisica,EstadoConservacion,EstaFirmado,CodigoInventario,Descripcion")] CopiaFisica copiaFisica)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(copiaFisica);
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", copiaFisica.IdEjemplarUsuario);
            ViewData["IdUbicacionFisica"] = new SelectList(_context.UbicacionFisica, "IdUbicacionFisica", "NombreUbicacion", copiaFisica.IdUbicacionFisica);
            return View(copiaFisica);
        }

        // GET: CopiaFisica/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var copiaFisica = await _context.CopiaFisica.FindAsync(id);
            if (copiaFisica == null)
            {
                return NotFound();
            }
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", copiaFisica.IdEjemplarUsuario);
            ViewData["IdUbicacionFisica"] = new SelectList(_context.UbicacionFisica, "IdUbicacionFisica", "NombreUbicacion", copiaFisica.IdUbicacionFisica);
            return View(copiaFisica);
        }

        // POST: CopiaFisica/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdCopiaFisica,IdEjemplarUsuario,IdUbicacionFisica,EstadoConservacion,EstaFirmado,CodigoInventario,Descripcion")] CopiaFisica copiaFisica)
        {
            if (id != copiaFisica.IdCopiaFisica)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(copiaFisica);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CopiaFisicaExists(copiaFisica.IdCopiaFisica))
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", copiaFisica.IdEjemplarUsuario);
            ViewData["IdUbicacionFisica"] = new SelectList(_context.UbicacionFisica, "IdUbicacionFisica", "NombreUbicacion", copiaFisica.IdUbicacionFisica);
            return View(copiaFisica);
        }

        // GET: CopiaFisica/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var copiaFisica = await _context.CopiaFisica
                .Include(c => c.IdEjemplarUsuarioNavigation)
                .Include(c => c.IdUbicacionFisicaNavigation)
                .FirstOrDefaultAsync(m => m.IdCopiaFisica == id);
            if (copiaFisica == null)
            {
                return NotFound();
            }

            return View(copiaFisica);
        }

        // POST: CopiaFisica/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var copiaFisica = await _context.CopiaFisica.FindAsync(id);
            if (copiaFisica != null)
            {
                _context.CopiaFisica.Remove(copiaFisica);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CopiaFisicaExists(long id)
        {
            return _context.CopiaFisica.Any(e => e.IdCopiaFisica == id);
        }
    }
}
