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
    public class ConsentimientoPrivacidadController : Controller
    {
        private readonly BookTrackerContext _context;

        public ConsentimientoPrivacidadController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ConsentimientoPrivacidad
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ConsentimientoPrivacidad.Include(c => c.IdUsuarioNavigation).Include(c => c.IdVersionAvisoPrivacidadNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdConsentimientoPrivacidad)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ConsentimientoPrivacidad/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var consentimientoPrivacidad = await _context.ConsentimientoPrivacidad
                .Include(c => c.IdUsuarioNavigation)
                .Include(c => c.IdVersionAvisoPrivacidadNavigation)
                .FirstOrDefaultAsync(m => m.IdConsentimientoPrivacidad == id);
            if (consentimientoPrivacidad == null)
            {
                return NotFound();
            }

            return View(consentimientoPrivacidad);
        }

        // GET: ConsentimientoPrivacidad/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            ViewData["IdVersionAvisoPrivacidad"] = new SelectList(_context.VersionAvisoPrivacidad, "IdVersionAvisoPrivacidad", "NumeroVersion");
            return View();
        }

        // POST: ConsentimientoPrivacidad/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdConsentimientoPrivacidad,IdUsuario,IdVersionAvisoPrivacidad,FechaAceptacion,IpAceptacion,Descripcion")] ConsentimientoPrivacidad consentimientoPrivacidad)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(consentimientoPrivacidad);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", consentimientoPrivacidad.IdUsuario);
            ViewData["IdVersionAvisoPrivacidad"] = new SelectList(_context.VersionAvisoPrivacidad, "IdVersionAvisoPrivacidad", "NumeroVersion", consentimientoPrivacidad.IdVersionAvisoPrivacidad);
            return View(consentimientoPrivacidad);
        }

        // GET: ConsentimientoPrivacidad/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var consentimientoPrivacidad = await _context.ConsentimientoPrivacidad.FindAsync(id);
            if (consentimientoPrivacidad == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", consentimientoPrivacidad.IdUsuario);
            ViewData["IdVersionAvisoPrivacidad"] = new SelectList(_context.VersionAvisoPrivacidad, "IdVersionAvisoPrivacidad", "NumeroVersion", consentimientoPrivacidad.IdVersionAvisoPrivacidad);
            return View(consentimientoPrivacidad);
        }

        // POST: ConsentimientoPrivacidad/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdConsentimientoPrivacidad,IdUsuario,IdVersionAvisoPrivacidad,FechaAceptacion,IpAceptacion,Descripcion")] ConsentimientoPrivacidad consentimientoPrivacidad)
        {
            if (id != consentimientoPrivacidad.IdConsentimientoPrivacidad)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(consentimientoPrivacidad);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ConsentimientoPrivacidadExists(consentimientoPrivacidad.IdConsentimientoPrivacidad))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", consentimientoPrivacidad.IdUsuario);
            ViewData["IdVersionAvisoPrivacidad"] = new SelectList(_context.VersionAvisoPrivacidad, "IdVersionAvisoPrivacidad", "NumeroVersion", consentimientoPrivacidad.IdVersionAvisoPrivacidad);
            return View(consentimientoPrivacidad);
        }

        // GET: ConsentimientoPrivacidad/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var consentimientoPrivacidad = await _context.ConsentimientoPrivacidad
                .Include(c => c.IdUsuarioNavigation)
                .Include(c => c.IdVersionAvisoPrivacidadNavigation)
                .FirstOrDefaultAsync(m => m.IdConsentimientoPrivacidad == id);
            if (consentimientoPrivacidad == null)
            {
                return NotFound();
            }

            return View(consentimientoPrivacidad);
        }

        // POST: ConsentimientoPrivacidad/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var consentimientoPrivacidad = await _context.ConsentimientoPrivacidad.FindAsync(id);
            if (consentimientoPrivacidad != null)
            {
                _context.ConsentimientoPrivacidad.Remove(consentimientoPrivacidad);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ConsentimientoPrivacidadExists(long id)
        {
            return _context.ConsentimientoPrivacidad.Any(e => e.IdConsentimientoPrivacidad == id);
        }
    }
}
