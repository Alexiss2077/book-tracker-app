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
    public class ColeccionEjemplarController : Controller
    {
        private readonly BookTrackerContext _context;

        public ColeccionEjemplarController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ColeccionEjemplar
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ColeccionEjemplar.Include(c => c.IdColeccionNavigation).Include(c => c.IdEjemplarUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdColeccionEjemplar)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ColeccionEjemplar/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var coleccionEjemplar = await _context.ColeccionEjemplar
                .Include(c => c.IdColeccionNavigation)
                .Include(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdColeccionEjemplar == id);
            if (coleccionEjemplar == null)
            {
                return NotFound();
            }

            return View(coleccionEjemplar);
        }

        // GET: ColeccionEjemplar/Create
        public IActionResult Create()
        {
            ViewData["IdColeccion"] = new SelectList(_context.Coleccion, "IdColeccion", "NombreColeccion");
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            return View();
        }

        // POST: ColeccionEjemplar/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdColeccionEjemplar,IdColeccion,IdEjemplarUsuario,Descripcion")] ColeccionEjemplar coleccionEjemplar)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(coleccionEjemplar);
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
            ViewData["IdColeccion"] = new SelectList(_context.Coleccion, "IdColeccion", "NombreColeccion", coleccionEjemplar.IdColeccion);
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", coleccionEjemplar.IdEjemplarUsuario);
            return View(coleccionEjemplar);
        }

        // GET: ColeccionEjemplar/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var coleccionEjemplar = await _context.ColeccionEjemplar.FindAsync(id);
            if (coleccionEjemplar == null)
            {
                return NotFound();
            }
            ViewData["IdColeccion"] = new SelectList(_context.Coleccion, "IdColeccion", "NombreColeccion", coleccionEjemplar.IdColeccion);
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", coleccionEjemplar.IdEjemplarUsuario);
            return View(coleccionEjemplar);
        }

        // POST: ColeccionEjemplar/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdColeccionEjemplar,IdColeccion,IdEjemplarUsuario,Descripcion")] ColeccionEjemplar coleccionEjemplar)
        {
            if (id != coleccionEjemplar.IdColeccionEjemplar)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(coleccionEjemplar);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ColeccionEjemplarExists(coleccionEjemplar.IdColeccionEjemplar))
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
            ViewData["IdColeccion"] = new SelectList(_context.Coleccion, "IdColeccion", "NombreColeccion", coleccionEjemplar.IdColeccion);
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", coleccionEjemplar.IdEjemplarUsuario);
            return View(coleccionEjemplar);
        }

        // GET: ColeccionEjemplar/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var coleccionEjemplar = await _context.ColeccionEjemplar
                .Include(c => c.IdColeccionNavigation)
                .Include(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdColeccionEjemplar == id);
            if (coleccionEjemplar == null)
            {
                return NotFound();
            }

            return View(coleccionEjemplar);
        }

        // POST: ColeccionEjemplar/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var coleccionEjemplar = await _context.ColeccionEjemplar.FindAsync(id);
            if (coleccionEjemplar != null)
            {
                _context.ColeccionEjemplar.Remove(coleccionEjemplar);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ColeccionEjemplarExists(long id)
        {
            return _context.ColeccionEjemplar.Any(e => e.IdColeccionEjemplar == id);
        }
    }
}
