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
    public class SuscripcionLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public SuscripcionLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: SuscripcionLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.SuscripcionLectura.Include(s => s.IdFuenteAdquisicionNavigation).Include(s => s.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdSuscripcionLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: SuscripcionLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var suscripcionLectura = await _context.SuscripcionLectura
                .Include(s => s.IdFuenteAdquisicionNavigation)
                .Include(s => s.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdSuscripcionLectura == id);
            if (suscripcionLectura == null)
            {
                return NotFound();
            }

            return View(suscripcionLectura);
        }

        // GET: SuscripcionLectura/Create
        public IActionResult Create()
        {
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: SuscripcionLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdSuscripcionLectura,IdUsuario,IdFuenteAdquisicion,NombrePlan,EstadoSuscripcion,FechaInicio,FechaVencimiento,Descripcion")] SuscripcionLectura suscripcionLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(suscripcionLectura);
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
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente", suscripcionLectura.IdFuenteAdquisicion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", suscripcionLectura.IdUsuario);
            return View(suscripcionLectura);
        }

        // GET: SuscripcionLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var suscripcionLectura = await _context.SuscripcionLectura.FindAsync(id);
            if (suscripcionLectura == null)
            {
                return NotFound();
            }
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente", suscripcionLectura.IdFuenteAdquisicion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", suscripcionLectura.IdUsuario);
            return View(suscripcionLectura);
        }

        // POST: SuscripcionLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdSuscripcionLectura,IdUsuario,IdFuenteAdquisicion,NombrePlan,EstadoSuscripcion,FechaInicio,FechaVencimiento,Descripcion")] SuscripcionLectura suscripcionLectura)
        {
            if (id != suscripcionLectura.IdSuscripcionLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(suscripcionLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SuscripcionLecturaExists(suscripcionLectura.IdSuscripcionLectura))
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
            ViewData["IdFuenteAdquisicion"] = new SelectList(_context.FuenteAdquisicion, "IdFuenteAdquisicion", "NombreFuente", suscripcionLectura.IdFuenteAdquisicion);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", suscripcionLectura.IdUsuario);
            return View(suscripcionLectura);
        }

        // GET: SuscripcionLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var suscripcionLectura = await _context.SuscripcionLectura
                .Include(s => s.IdFuenteAdquisicionNavigation)
                .Include(s => s.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdSuscripcionLectura == id);
            if (suscripcionLectura == null)
            {
                return NotFound();
            }

            return View(suscripcionLectura);
        }

        // POST: SuscripcionLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var suscripcionLectura = await _context.SuscripcionLectura.FindAsync(id);
            if (suscripcionLectura != null)
            {
                _context.SuscripcionLectura.Remove(suscripcionLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SuscripcionLecturaExists(long id)
        {
            return _context.SuscripcionLectura.Any(e => e.IdSuscripcionLectura == id);
        }
    }
}
