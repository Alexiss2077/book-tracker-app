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
    [Authorize(Policy = "Permiso:CAT_CREAR_LIBRO")]
    public class LibroAutorController : Controller
    {
        private readonly BookTrackerContext _context;

        public LibroAutorController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: LibroAutor
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.LibroAutor.Include(l => l.IdAutorNavigation).Include(l => l.IdLibroNavigation).Include(l => l.IdTipoColaboradorNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdLibroAutor)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: LibroAutor/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroAutor = await _context.LibroAutor
                .Include(l => l.IdAutorNavigation)
                .Include(l => l.IdLibroNavigation)
                .Include(l => l.IdTipoColaboradorNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroAutor == id);
            if (libroAutor == null)
            {
                return NotFound();
            }

            return View(libroAutor);
        }

        // GET: LibroAutor/Create
        public IActionResult Create()
        {
            ViewData["IdAutor"] = new SelectList(_context.Autor, "IdAutor", "Nombre");
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal");
            ViewData["IdTipoColaborador"] = new SelectList(_context.TipoColaborador, "IdTipoColaborador", "NombreTipo");
            return View();
        }

        // POST: LibroAutor/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdLibroAutor,IdLibro,IdAutor,IdTipoColaborador,OrdenCredito,Descripcion")] LibroAutor libroAutor)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(libroAutor);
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
            ViewData["IdAutor"] = new SelectList(_context.Autor, "IdAutor", "Nombre", libroAutor.IdAutor);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroAutor.IdLibro);
            ViewData["IdTipoColaborador"] = new SelectList(_context.TipoColaborador, "IdTipoColaborador", "NombreTipo", libroAutor.IdTipoColaborador);
            return View(libroAutor);
        }

        // GET: LibroAutor/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroAutor = await _context.LibroAutor.FindAsync(id);
            if (libroAutor == null)
            {
                return NotFound();
            }
            ViewData["IdAutor"] = new SelectList(_context.Autor, "IdAutor", "Nombre", libroAutor.IdAutor);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroAutor.IdLibro);
            ViewData["IdTipoColaborador"] = new SelectList(_context.TipoColaborador, "IdTipoColaborador", "NombreTipo", libroAutor.IdTipoColaborador);
            return View(libroAutor);
        }

        // POST: LibroAutor/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdLibroAutor,IdLibro,IdAutor,IdTipoColaborador,OrdenCredito,Descripcion")] LibroAutor libroAutor)
        {
            if (id != libroAutor.IdLibroAutor)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(libroAutor);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LibroAutorExists(libroAutor.IdLibroAutor))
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
            ViewData["IdAutor"] = new SelectList(_context.Autor, "IdAutor", "Nombre", libroAutor.IdAutor);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroAutor.IdLibro);
            ViewData["IdTipoColaborador"] = new SelectList(_context.TipoColaborador, "IdTipoColaborador", "NombreTipo", libroAutor.IdTipoColaborador);
            return View(libroAutor);
        }

        // GET: LibroAutor/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroAutor = await _context.LibroAutor
                .Include(l => l.IdAutorNavigation)
                .Include(l => l.IdLibroNavigation)
                .Include(l => l.IdTipoColaboradorNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroAutor == id);
            if (libroAutor == null)
            {
                return NotFound();
            }

            return View(libroAutor);
        }

        // POST: LibroAutor/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var libroAutor = await _context.LibroAutor.FindAsync(id);
            if (libroAutor != null)
            {
                _context.LibroAutor.Remove(libroAutor);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LibroAutorExists(long id)
        {
            return _context.LibroAutor.Any(e => e.IdLibroAutor == id);
        }
    }
}
