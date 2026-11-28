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
    public class AdquisicionController : Controller
    {
        private readonly BookTrackerContext _context;

        public AdquisicionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: Adquisicion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.Adquisicion.Include(a => a.IdEjemplarUsuarioNavigation).Include(a => a.IdFuenteAdquisicionNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdAdquisicion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: Adquisicion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var adquisicion = await _context.Adquisicion
                .Include(a => a.IdEjemplarUsuarioNavigation)
                .Include(a => a.IdFuenteAdquisicionNavigation)
                .FirstOrDefaultAsync(m => m.IdAdquisicion == id);
            if (adquisicion == null)
            {
                return NotFound();
            }

            return View(adquisicion);
        }

        // GET: Adquisicion/Create
        public IActionResult Create()
        {
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente");
            return View();
        }

        // POST: Adquisicion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdAdquisicion,IdEjemplarUsuario,IdFuenteAdquisicion,TipoAdquisicion,FechaAdquisicion,PrecioPagado,Moneda,Descripcion")] Adquisicion adquisicion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(adquisicion);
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", adquisicion.IdEjemplarUsuario);
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente", adquisicion.IdFuenteAdquisicion);
            return View(adquisicion);
        }

        // GET: Adquisicion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var adquisicion = await _context.Adquisicion.FindAsync(id);
            if (adquisicion == null)
            {
                return NotFound();
            }
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", adquisicion.IdEjemplarUsuario);
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente", adquisicion.IdFuenteAdquisicion);
            return View(adquisicion);
        }

        // POST: Adquisicion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdAdquisicion,IdEjemplarUsuario,IdFuenteAdquisicion,TipoAdquisicion,FechaAdquisicion,PrecioPagado,Moneda,Descripcion")] Adquisicion adquisicion)
        {
            if (id != adquisicion.IdAdquisicion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(adquisicion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AdquisicionExists(adquisicion.IdAdquisicion))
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", adquisicion.IdEjemplarUsuario);
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente", adquisicion.IdFuenteAdquisicion);
            return View(adquisicion);
        }

        // GET: Adquisicion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var adquisicion = await _context.Adquisicion
                .Include(a => a.IdEjemplarUsuarioNavigation)
                .Include(a => a.IdFuenteAdquisicionNavigation)
                .FirstOrDefaultAsync(m => m.IdAdquisicion == id);
            if (adquisicion == null)
            {
                return NotFound();
            }

            return View(adquisicion);
        }

        // POST: Adquisicion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var adquisicion = await _context.Adquisicion.FindAsync(id);
            if (adquisicion != null)
            {
                _context.Adquisicion.Remove(adquisicion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AdquisicionExists(long id)
        {
            return _context.Adquisicion.Any(e => e.IdAdquisicion == id);
        }
    }
}
