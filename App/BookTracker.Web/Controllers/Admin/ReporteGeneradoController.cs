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
    [Authorize(Policy = "Permiso:AUD_CONSULTAR_BITACORA")]
    public class ReporteGeneradoController : Controller
    {
        private readonly BookTrackerContext _context;

        public ReporteGeneradoController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ReporteGenerado
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ReporteGenerado.Include(r => r.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdReporteGenerado)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ReporteGenerado/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reporteGenerado = await _context.ReporteGenerado
                .Include(r => r.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdReporteGenerado == id);
            if (reporteGenerado == null)
            {
                return NotFound();
            }

            return View(reporteGenerado);
        }

        // GET: ReporteGenerado/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: ReporteGenerado/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdReporteGenerado,IdUsuario,TipoReporte,FormatoExportacion,RutaArchivo,FechaGeneracion,Descripcion")] ReporteGenerado reporteGenerado)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(reporteGenerado);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", reporteGenerado.IdUsuario);
            return View(reporteGenerado);
        }

        // GET: ReporteGenerado/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reporteGenerado = await _context.ReporteGenerado.FindAsync(id);
            if (reporteGenerado == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", reporteGenerado.IdUsuario);
            return View(reporteGenerado);
        }

        // POST: ReporteGenerado/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdReporteGenerado,IdUsuario,TipoReporte,FormatoExportacion,RutaArchivo,FechaGeneracion,Descripcion")] ReporteGenerado reporteGenerado)
        {
            if (id != reporteGenerado.IdReporteGenerado)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(reporteGenerado);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ReporteGeneradoExists(reporteGenerado.IdReporteGenerado))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", reporteGenerado.IdUsuario);
            return View(reporteGenerado);
        }

        // GET: ReporteGenerado/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reporteGenerado = await _context.ReporteGenerado
                .Include(r => r.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdReporteGenerado == id);
            if (reporteGenerado == null)
            {
                return NotFound();
            }

            return View(reporteGenerado);
        }

        // POST: ReporteGenerado/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var reporteGenerado = await _context.ReporteGenerado.FindAsync(id);
            if (reporteGenerado != null)
            {
                _context.ReporteGenerado.Remove(reporteGenerado);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ReporteGeneradoExists(long id)
        {
            return _context.ReporteGenerado.Any(e => e.IdReporteGenerado == id);
        }
    }
}
