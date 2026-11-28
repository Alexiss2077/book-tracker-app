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
    public class ImportacionBibliotecaController : Controller
    {
        private readonly BookTrackerContext _context;

        public ImportacionBibliotecaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: ImportacionBiblioteca
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.ImportacionBiblioteca.Include(i => i.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdImportacionBiblioteca)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: ImportacionBiblioteca/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var importacionBiblioteca = await _context.ImportacionBiblioteca
                .Include(i => i.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdImportacionBiblioteca == id);
            if (importacionBiblioteca == null)
            {
                return NotFound();
            }

            return View(importacionBiblioteca);
        }

        // GET: ImportacionBiblioteca/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: ImportacionBiblioteca/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdImportacionBiblioteca,IdUsuario,OrigenPlataforma,NombreArchivo,TotalFilas,FilasExitosas,EstadoImportacion,FechaImportacion,Descripcion")] ImportacionBiblioteca importacionBiblioteca)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(importacionBiblioteca);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", importacionBiblioteca.IdUsuario);
            return View(importacionBiblioteca);
        }

        // GET: ImportacionBiblioteca/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var importacionBiblioteca = await _context.ImportacionBiblioteca.FindAsync(id);
            if (importacionBiblioteca == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", importacionBiblioteca.IdUsuario);
            return View(importacionBiblioteca);
        }

        // POST: ImportacionBiblioteca/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdImportacionBiblioteca,IdUsuario,OrigenPlataforma,NombreArchivo,TotalFilas,FilasExitosas,EstadoImportacion,FechaImportacion,Descripcion")] ImportacionBiblioteca importacionBiblioteca)
        {
            if (id != importacionBiblioteca.IdImportacionBiblioteca)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(importacionBiblioteca);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ImportacionBibliotecaExists(importacionBiblioteca.IdImportacionBiblioteca))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", importacionBiblioteca.IdUsuario);
            return View(importacionBiblioteca);
        }

        // GET: ImportacionBiblioteca/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var importacionBiblioteca = await _context.ImportacionBiblioteca
                .Include(i => i.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdImportacionBiblioteca == id);
            if (importacionBiblioteca == null)
            {
                return NotFound();
            }

            return View(importacionBiblioteca);
        }

        // POST: ImportacionBiblioteca/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var importacionBiblioteca = await _context.ImportacionBiblioteca.FindAsync(id);
            if (importacionBiblioteca != null)
            {
                _context.ImportacionBiblioteca.Remove(importacionBiblioteca);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ImportacionBibliotecaExists(long id)
        {
            return _context.ImportacionBiblioteca.Any(e => e.IdImportacionBiblioteca == id);
        }
    }
}
