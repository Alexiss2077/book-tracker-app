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
    [Authorize(Policy = "Permiso:BIB_GESTION_PROPIA")]
    public class EstanteEjemplarController : Controller
    {
        private readonly BookTrackerContext _context;

        public EstanteEjemplarController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: EstanteEjemplar
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.EstanteEjemplar.Include(e => e.IdEjemplarUsuarioNavigation).Include(e => e.IdEstanteNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdEstanteEjemplar)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: EstanteEjemplar/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estanteEjemplar = await _context.EstanteEjemplar
                .Include(e => e.IdEjemplarUsuarioNavigation)
                .Include(e => e.IdEstanteNavigation)
                .FirstOrDefaultAsync(m => m.IdEstanteEjemplar == id);
            if (estanteEjemplar == null)
            {
                return NotFound();
            }

            return View(estanteEjemplar);
        }

        // GET: EstanteEjemplar/Create
        public IActionResult Create()
        {
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            ViewData["IdEstante"] = new SelectList(_context.Estante, "IdEstante", "NombreEstante");
            return View();
        }

        // POST: EstanteEjemplar/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdEstanteEjemplar,IdEstante,IdEjemplarUsuario,OrdenEstante,Descripcion")] EstanteEjemplar estanteEjemplar)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(estanteEjemplar);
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", estanteEjemplar.IdEjemplarUsuario);
            ViewData["IdEstante"] = new SelectList(_context.Estante, "IdEstante", "NombreEstante", estanteEjemplar.IdEstante);
            return View(estanteEjemplar);
        }

        // GET: EstanteEjemplar/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estanteEjemplar = await _context.EstanteEjemplar.FindAsync(id);
            if (estanteEjemplar == null)
            {
                return NotFound();
            }
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", estanteEjemplar.IdEjemplarUsuario);
            ViewData["IdEstante"] = new SelectList(_context.Estante, "IdEstante", "NombreEstante", estanteEjemplar.IdEstante);
            return View(estanteEjemplar);
        }

        // POST: EstanteEjemplar/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdEstanteEjemplar,IdEstante,IdEjemplarUsuario,OrdenEstante,Descripcion")] EstanteEjemplar estanteEjemplar)
        {
            if (id != estanteEjemplar.IdEstanteEjemplar)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(estanteEjemplar);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EstanteEjemplarExists(estanteEjemplar.IdEstanteEjemplar))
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", estanteEjemplar.IdEjemplarUsuario);
            ViewData["IdEstante"] = new SelectList(_context.Estante, "IdEstante", "NombreEstante", estanteEjemplar.IdEstante);
            return View(estanteEjemplar);
        }

        // GET: EstanteEjemplar/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estanteEjemplar = await _context.EstanteEjemplar
                .Include(e => e.IdEjemplarUsuarioNavigation)
                .Include(e => e.IdEstanteNavigation)
                .FirstOrDefaultAsync(m => m.IdEstanteEjemplar == id);
            if (estanteEjemplar == null)
            {
                return NotFound();
            }

            return View(estanteEjemplar);
        }

        // POST: EstanteEjemplar/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var estanteEjemplar = await _context.EstanteEjemplar.FindAsync(id);
            if (estanteEjemplar != null)
            {
                _context.EstanteEjemplar.Remove(estanteEjemplar);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EstanteEjemplarExists(long id)
        {
            return _context.EstanteEjemplar.Any(e => e.IdEstanteEjemplar == id);
        }
    }
}
