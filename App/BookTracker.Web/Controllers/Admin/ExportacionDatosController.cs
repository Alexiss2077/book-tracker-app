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
    public class ExportacionDatosController : Controller
    {
        private readonly BookTrackerContext _context;

        public ExportacionDatosController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ExportacionDatos
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ExportacionDatos.Include(e => e.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdExportacionDatos)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ExportacionDatos/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exportacionDatos = await _context.ExportacionDatos
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdExportacionDatos == id);
            if (exportacionDatos == null)
            {
                return NotFound();
            }

            return View(exportacionDatos);
        }

        // GET: ExportacionDatos/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: ExportacionDatos/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdExportacionDatos,IdUsuario,FormatoArchivo,EstadoExportacion,HashSha256,FechaSolicitud,FechaExpiracion,Descripcion")] ExportacionDatos exportacionDatos)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(exportacionDatos);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", exportacionDatos.IdUsuario);
            return View(exportacionDatos);
        }

        // GET: ExportacionDatos/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exportacionDatos = await _context.ExportacionDatos.FindAsync(id);
            if (exportacionDatos == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", exportacionDatos.IdUsuario);
            return View(exportacionDatos);
        }

        // POST: ExportacionDatos/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdExportacionDatos,IdUsuario,FormatoArchivo,EstadoExportacion,HashSha256,FechaSolicitud,FechaExpiracion,Descripcion")] ExportacionDatos exportacionDatos)
        {
            if (id != exportacionDatos.IdExportacionDatos)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(exportacionDatos);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ExportacionDatosExists(exportacionDatos.IdExportacionDatos))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", exportacionDatos.IdUsuario);
            return View(exportacionDatos);
        }

        // GET: ExportacionDatos/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exportacionDatos = await _context.ExportacionDatos
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdExportacionDatos == id);
            if (exportacionDatos == null)
            {
                return NotFound();
            }

            return View(exportacionDatos);
        }

        // POST: ExportacionDatos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var exportacionDatos = await _context.ExportacionDatos.FindAsync(id);
            if (exportacionDatos != null)
            {
                _context.ExportacionDatos.Remove(exportacionDatos);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ExportacionDatosExists(long id)
        {
            return _context.ExportacionDatos.Any(e => e.IdExportacionDatos == id);
        }
    }
}
