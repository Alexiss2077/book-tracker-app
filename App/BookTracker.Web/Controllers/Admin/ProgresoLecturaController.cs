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
    [Authorize(Policy = "Permiso:LEC_REGISTRAR_SESION")]
    public class ProgresoLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public ProgresoLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ProgresoLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ProgresoLectura.Include(p => p.IdCicloLecturaNavigation).Include(p => p.IdSesionLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdProgresoLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ProgresoLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var progresoLectura = await _context.ProgresoLectura
                .Include(p => p.IdCicloLecturaNavigation)
                .Include(p => p.IdSesionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdProgresoLectura == id);
            if (progresoLectura == null)
            {
                return NotFound();
            }

            return View(progresoLectura);
        }

        // GET: ProgresoLectura/Create
        public IActionResult Create()
        {
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo");
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion");
            return View();
        }

        // POST: ProgresoLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdProgresoLectura,IdCicloLectura,IdSesionLectura,PaginaActual,PorcentajeAvance,FechaRegistro,Descripcion")] ProgresoLectura progresoLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(progresoLectura);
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
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", progresoLectura.IdCicloLectura);
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", progresoLectura.IdSesionLectura);
            return View(progresoLectura);
        }

        // GET: ProgresoLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var progresoLectura = await _context.ProgresoLectura.FindAsync(id);
            if (progresoLectura == null)
            {
                return NotFound();
            }
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", progresoLectura.IdCicloLectura);
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", progresoLectura.IdSesionLectura);
            return View(progresoLectura);
        }

        // POST: ProgresoLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdProgresoLectura,IdCicloLectura,IdSesionLectura,PaginaActual,PorcentajeAvance,FechaRegistro,Descripcion")] ProgresoLectura progresoLectura)
        {
            if (id != progresoLectura.IdProgresoLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(progresoLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProgresoLecturaExists(progresoLectura.IdProgresoLectura))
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
            ViewData["IdCicloLectura"] = new SelectList(_context.CicloLectura, "IdCicloLectura", "EstadoCiclo", progresoLectura.IdCicloLectura);
            ViewData["IdSesionLectura"] = new SelectList(_context.SesionLectura, "IdSesionLectura", "Descripcion", progresoLectura.IdSesionLectura);
            return View(progresoLectura);
        }

        // GET: ProgresoLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var progresoLectura = await _context.ProgresoLectura
                .Include(p => p.IdCicloLecturaNavigation)
                .Include(p => p.IdSesionLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdProgresoLectura == id);
            if (progresoLectura == null)
            {
                return NotFound();
            }

            return View(progresoLectura);
        }

        // POST: ProgresoLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var progresoLectura = await _context.ProgresoLectura.FindAsync(id);
            if (progresoLectura != null)
            {
                _context.ProgresoLectura.Remove(progresoLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProgresoLecturaExists(long id)
        {
            return _context.ProgresoLectura.Any(e => e.IdProgresoLectura == id);
        }
    }
}
