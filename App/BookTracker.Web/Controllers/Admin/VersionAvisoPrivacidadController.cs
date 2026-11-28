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
    [Authorize(Policy = "Permiso:ARCO_RESOLVER")]
    public class VersionAvisoPrivacidadController : Controller
    {
        private readonly BookTrackerContext _context;

        public VersionAvisoPrivacidadController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: VersionAvisoPrivacidad
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.VersionAvisoPrivacidad;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdVersionAvisoPrivacidad)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: VersionAvisoPrivacidad/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var versionAvisoPrivacidad = await _context.VersionAvisoPrivacidad
                .FirstOrDefaultAsync(m => m.IdVersionAvisoPrivacidad == id);
            if (versionAvisoPrivacidad == null)
            {
                return NotFound();
            }

            return View(versionAvisoPrivacidad);
        }

        // GET: VersionAvisoPrivacidad/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: VersionAvisoPrivacidad/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdVersionAvisoPrivacidad,NumeroVersion,ContenidoLegal,FechaVigencia,EsVigente,Descripcion")] VersionAvisoPrivacidad versionAvisoPrivacidad)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(versionAvisoPrivacidad);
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
            return View(versionAvisoPrivacidad);
        }

        // GET: VersionAvisoPrivacidad/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var versionAvisoPrivacidad = await _context.VersionAvisoPrivacidad.FindAsync(id);
            if (versionAvisoPrivacidad == null)
            {
                return NotFound();
            }
            return View(versionAvisoPrivacidad);
        }

        // POST: VersionAvisoPrivacidad/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdVersionAvisoPrivacidad,NumeroVersion,ContenidoLegal,FechaVigencia,EsVigente,Descripcion")] VersionAvisoPrivacidad versionAvisoPrivacidad)
        {
            if (id != versionAvisoPrivacidad.IdVersionAvisoPrivacidad)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(versionAvisoPrivacidad);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VersionAvisoPrivacidadExists(versionAvisoPrivacidad.IdVersionAvisoPrivacidad))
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
            return View(versionAvisoPrivacidad);
        }

        // GET: VersionAvisoPrivacidad/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var versionAvisoPrivacidad = await _context.VersionAvisoPrivacidad
                .FirstOrDefaultAsync(m => m.IdVersionAvisoPrivacidad == id);
            if (versionAvisoPrivacidad == null)
            {
                return NotFound();
            }

            return View(versionAvisoPrivacidad);
        }

        // POST: VersionAvisoPrivacidad/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var versionAvisoPrivacidad = await _context.VersionAvisoPrivacidad.FindAsync(id);
            if (versionAvisoPrivacidad != null)
            {
                _context.VersionAvisoPrivacidad.Remove(versionAvisoPrivacidad);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool VersionAvisoPrivacidadExists(long id)
        {
            return _context.VersionAvisoPrivacidad.Any(e => e.IdVersionAvisoPrivacidad == id);
        }
    }
}
