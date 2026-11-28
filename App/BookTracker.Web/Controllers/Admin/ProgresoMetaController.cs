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
    public class ProgresoMetaController : Controller
    {
        private readonly BookTrackerContext _context;

        public ProgresoMetaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ProgresoMeta
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ProgresoMeta.Include(p => p.IdMetaLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdProgresoMeta)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ProgresoMeta/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var progresoMeta = await _context.ProgresoMeta
                .Include(p => p.IdMetaLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdProgresoMeta == id);
            if (progresoMeta == null)
            {
                return NotFound();
            }

            return View(progresoMeta);
        }

        // GET: ProgresoMeta/Create
        public IActionResult Create()
        {
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta");
            return View();
        }

        // POST: ProgresoMeta/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdProgresoMeta,IdMetaLectura,ValorAcumulado,PorcentajeCumplimiento,FechaCorte,Descripcion")] ProgresoMeta progresoMeta)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(progresoMeta);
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
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta", progresoMeta.IdMetaLectura);
            return View(progresoMeta);
        }

        // GET: ProgresoMeta/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var progresoMeta = await _context.ProgresoMeta.FindAsync(id);
            if (progresoMeta == null)
            {
                return NotFound();
            }
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta", progresoMeta.IdMetaLectura);
            return View(progresoMeta);
        }

        // POST: ProgresoMeta/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdProgresoMeta,IdMetaLectura,ValorAcumulado,PorcentajeCumplimiento,FechaCorte,Descripcion")] ProgresoMeta progresoMeta)
        {
            if (id != progresoMeta.IdProgresoMeta)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(progresoMeta);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProgresoMetaExists(progresoMeta.IdProgresoMeta))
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
            ViewData["IdMetaLectura"] = new SelectList(_context.MetaLectura, "IdMetaLectura", "TituloMeta", progresoMeta.IdMetaLectura);
            return View(progresoMeta);
        }

        // GET: ProgresoMeta/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var progresoMeta = await _context.ProgresoMeta
                .Include(p => p.IdMetaLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdProgresoMeta == id);
            if (progresoMeta == null)
            {
                return NotFound();
            }

            return View(progresoMeta);
        }

        // POST: ProgresoMeta/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var progresoMeta = await _context.ProgresoMeta.FindAsync(id);
            if (progresoMeta != null)
            {
                _context.ProgresoMeta.Remove(progresoMeta);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProgresoMetaExists(long id)
        {
            return _context.ProgresoMeta.Any(e => e.IdProgresoMeta == id);
        }
    }
}
