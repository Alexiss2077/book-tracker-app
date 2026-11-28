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
    public class EtiquetaEjemplarController : Controller
    {
        private readonly BookTrackerContext _context;

        public EtiquetaEjemplarController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: EtiquetaEjemplar
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.EtiquetaEjemplar.Include(e => e.IdEjemplarUsuarioNavigation).Include(e => e.IdEtiquetaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdEtiquetaEjemplar)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: EtiquetaEjemplar/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var etiquetaEjemplar = await _context.EtiquetaEjemplar
                .Include(e => e.IdEjemplarUsuarioNavigation)
                .Include(e => e.IdEtiquetaNavigation)
                .FirstOrDefaultAsync(m => m.IdEtiquetaEjemplar == id);
            if (etiquetaEjemplar == null)
            {
                return NotFound();
            }

            return View(etiquetaEjemplar);
        }

        // GET: EtiquetaEjemplar/Create
        public IActionResult Create()
        {
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta");
            return View();
        }

        // POST: EtiquetaEjemplar/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdEtiquetaEjemplar,IdEtiqueta,IdEjemplarUsuario,Descripcion")] EtiquetaEjemplar etiquetaEjemplar)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(etiquetaEjemplar);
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", etiquetaEjemplar.IdEjemplarUsuario);
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta", etiquetaEjemplar.IdEtiqueta);
            return View(etiquetaEjemplar);
        }

        // GET: EtiquetaEjemplar/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var etiquetaEjemplar = await _context.EtiquetaEjemplar.FindAsync(id);
            if (etiquetaEjemplar == null)
            {
                return NotFound();
            }
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", etiquetaEjemplar.IdEjemplarUsuario);
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta", etiquetaEjemplar.IdEtiqueta);
            return View(etiquetaEjemplar);
        }

        // POST: EtiquetaEjemplar/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdEtiquetaEjemplar,IdEtiqueta,IdEjemplarUsuario,Descripcion")] EtiquetaEjemplar etiquetaEjemplar)
        {
            if (id != etiquetaEjemplar.IdEtiquetaEjemplar)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(etiquetaEjemplar);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EtiquetaEjemplarExists(etiquetaEjemplar.IdEtiquetaEjemplar))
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", etiquetaEjemplar.IdEjemplarUsuario);
            ViewData["IdEtiqueta"] = new SelectList(_context.Etiqueta, "IdEtiqueta", "NombreEtiqueta", etiquetaEjemplar.IdEtiqueta);
            return View(etiquetaEjemplar);
        }

        // GET: EtiquetaEjemplar/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var etiquetaEjemplar = await _context.EtiquetaEjemplar
                .Include(e => e.IdEjemplarUsuarioNavigation)
                .Include(e => e.IdEtiquetaNavigation)
                .FirstOrDefaultAsync(m => m.IdEtiquetaEjemplar == id);
            if (etiquetaEjemplar == null)
            {
                return NotFound();
            }

            return View(etiquetaEjemplar);
        }

        // POST: EtiquetaEjemplar/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var etiquetaEjemplar = await _context.EtiquetaEjemplar.FindAsync(id);
            if (etiquetaEjemplar != null)
            {
                _context.EtiquetaEjemplar.Remove(etiquetaEjemplar);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EtiquetaEjemplarExists(long id)
        {
            return _context.EtiquetaEjemplar.Any(e => e.IdEtiquetaEjemplar == id);
        }
    }
}
