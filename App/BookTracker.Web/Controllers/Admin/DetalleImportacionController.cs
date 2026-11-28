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
    [Authorize(Policy = "Permiso:BIB_IMPORTAR_CSV")]
    public class DetalleImportacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public DetalleImportacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: DetalleImportacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.DetalleImportacion.Include(d => d.IdEjemplarUsuarioNavigation).Include(d => d.IdImportacionBibliotecaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdDetalleImportacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: DetalleImportacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var detalleImportacion = await _context.DetalleImportacion
                .Include(d => d.IdEjemplarUsuarioNavigation)
                .Include(d => d.IdImportacionBibliotecaNavigation)
                .FirstOrDefaultAsync(m => m.IdDetalleImportacion == id);
            if (detalleImportacion == null)
            {
                return NotFound();
            }

            return View(detalleImportacion);
        }

        // GET: DetalleImportacion/Create
        public IActionResult Create()
        {
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            ViewData["IdImportacionBiblioteca"] = new SelectList(_context.ImportacionBiblioteca, "IdImportacionBiblioteca", "NombreArchivo");
            return View();
        }

        // POST: DetalleImportacion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdDetalleImportacion,IdImportacionBiblioteca,IdEjemplarUsuario,NumeroFila,ResultadoFila,MensajeError,Descripcion")] DetalleImportacion detalleImportacion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(detalleImportacion);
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", detalleImportacion.IdEjemplarUsuario);
            ViewData["IdImportacionBiblioteca"] = new SelectList(_context.ImportacionBiblioteca, "IdImportacionBiblioteca", "NombreArchivo", detalleImportacion.IdImportacionBiblioteca);
            return View(detalleImportacion);
        }

        // GET: DetalleImportacion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var detalleImportacion = await _context.DetalleImportacion.FindAsync(id);
            if (detalleImportacion == null)
            {
                return NotFound();
            }
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", detalleImportacion.IdEjemplarUsuario);
            ViewData["IdImportacionBiblioteca"] = new SelectList(_context.ImportacionBiblioteca, "IdImportacionBiblioteca", "NombreArchivo", detalleImportacion.IdImportacionBiblioteca);
            return View(detalleImportacion);
        }

        // POST: DetalleImportacion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdDetalleImportacion,IdImportacionBiblioteca,IdEjemplarUsuario,NumeroFila,ResultadoFila,MensajeError,Descripcion")] DetalleImportacion detalleImportacion)
        {
            if (id != detalleImportacion.IdDetalleImportacion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(detalleImportacion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DetalleImportacionExists(detalleImportacion.IdDetalleImportacion))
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", detalleImportacion.IdEjemplarUsuario);
            ViewData["IdImportacionBiblioteca"] = new SelectList(_context.ImportacionBiblioteca, "IdImportacionBiblioteca", "NombreArchivo", detalleImportacion.IdImportacionBiblioteca);
            return View(detalleImportacion);
        }

        // GET: DetalleImportacion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var detalleImportacion = await _context.DetalleImportacion
                .Include(d => d.IdEjemplarUsuarioNavigation)
                .Include(d => d.IdImportacionBibliotecaNavigation)
                .FirstOrDefaultAsync(m => m.IdDetalleImportacion == id);
            if (detalleImportacion == null)
            {
                return NotFound();
            }

            return View(detalleImportacion);
        }

        // POST: DetalleImportacion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var detalleImportacion = await _context.DetalleImportacion.FindAsync(id);
            if (detalleImportacion != null)
            {
                _context.DetalleImportacion.Remove(detalleImportacion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool DetalleImportacionExists(long id)
        {
            return _context.DetalleImportacion.Any(e => e.IdDetalleImportacion == id);
        }
    }
}
