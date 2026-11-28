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
    public class ArchivoDigitalController : Controller
    {
        private readonly BookTrackerContext _context;

        public ArchivoDigitalController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ArchivoDigital
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ArchivoDigital.Include(a => a.IdEjemplarUsuarioNavigation).Include(a => a.IdSuscripcionLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdArchivoDigital)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ArchivoDigital/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var archivoDigital = await _context.ArchivoDigital
                .Include(a => a.IdEjemplarUsuarioNavigation)
                .Include(a => a.IdSuscripcionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdArchivoDigital == id);
            if (archivoDigital == null)
            {
                return NotFound();
            }

            return View(archivoDigital);
        }

        // GET: ArchivoDigital/Create
        public IActionResult Create()
        {
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            ViewData["IdSuscripcionLectura"] = new SelectList(_context.SuscripcionLectura, "IdSuscripcionLectura", "NombrePlan");
            return View();
        }

        // POST: ArchivoDigital/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdArchivoDigital,IdEjemplarUsuario,IdSuscripcionLectura,FormatoArchivo,RutaAlmacenamiento,TamanoBytes,HashSha256,Descripcion")] ArchivoDigital archivoDigital)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(archivoDigital);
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", archivoDigital.IdEjemplarUsuario);
            ViewData["IdSuscripcionLectura"] = new SelectList(_context.SuscripcionLectura, "IdSuscripcionLectura", "NombrePlan", archivoDigital.IdSuscripcionLectura);
            return View(archivoDigital);
        }

        // GET: ArchivoDigital/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var archivoDigital = await _context.ArchivoDigital.FindAsync(id);
            if (archivoDigital == null)
            {
                return NotFound();
            }
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", archivoDigital.IdEjemplarUsuario);
            ViewData["IdSuscripcionLectura"] = new SelectList(_context.SuscripcionLectura, "IdSuscripcionLectura", "NombrePlan", archivoDigital.IdSuscripcionLectura);
            return View(archivoDigital);
        }

        // POST: ArchivoDigital/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdArchivoDigital,IdEjemplarUsuario,IdSuscripcionLectura,FormatoArchivo,RutaAlmacenamiento,TamanoBytes,HashSha256,Descripcion")] ArchivoDigital archivoDigital)
        {
            if (id != archivoDigital.IdArchivoDigital)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(archivoDigital);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ArchivoDigitalExists(archivoDigital.IdArchivoDigital))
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", archivoDigital.IdEjemplarUsuario);
            ViewData["IdSuscripcionLectura"] = new SelectList(_context.SuscripcionLectura, "IdSuscripcionLectura", "NombrePlan", archivoDigital.IdSuscripcionLectura);
            return View(archivoDigital);
        }

        // GET: ArchivoDigital/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var archivoDigital = await _context.ArchivoDigital
                .Include(a => a.IdEjemplarUsuarioNavigation)
                .Include(a => a.IdSuscripcionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdArchivoDigital == id);
            if (archivoDigital == null)
            {
                return NotFound();
            }

            return View(archivoDigital);
        }

        // POST: ArchivoDigital/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var archivoDigital = await _context.ArchivoDigital.FindAsync(id);
            if (archivoDigital != null)
            {
                _context.ArchivoDigital.Remove(archivoDigital);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ArchivoDigitalExists(long id)
        {
            return _context.ArchivoDigital.Any(e => e.IdArchivoDigital == id);
        }
    }
}
