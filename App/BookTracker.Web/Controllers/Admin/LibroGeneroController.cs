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
    public class LibroGeneroController : Controller
    {
        private readonly BookTrackerContext _context;

        public LibroGeneroController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: LibroGenero
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.LibroGenero.Include(l => l.IdGeneroNavigation).Include(l => l.IdLibroNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdLibroGenero)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: LibroGenero/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroGenero = await _context.LibroGenero
                .Include(l => l.IdGeneroNavigation)
                .Include(l => l.IdLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroGenero == id);
            if (libroGenero == null)
            {
                return NotFound();
            }

            return View(libroGenero);
        }

        // GET: LibroGenero/Create
        public IActionResult Create()
        {
            ViewData["IdGenero"] = new SelectList(_context.Genero, "IdGenero", "NombreGenero");
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal");
            return View();
        }

        // POST: LibroGenero/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdLibroGenero,IdLibro,IdGenero,Descripcion")] LibroGenero libroGenero)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(libroGenero);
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
            ViewData["IdGenero"] = new SelectList(_context.Genero, "IdGenero", "NombreGenero", libroGenero.IdGenero);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroGenero.IdLibro);
            return View(libroGenero);
        }

        // GET: LibroGenero/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroGenero = await _context.LibroGenero.FindAsync(id);
            if (libroGenero == null)
            {
                return NotFound();
            }
            ViewData["IdGenero"] = new SelectList(_context.Genero, "IdGenero", "NombreGenero", libroGenero.IdGenero);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroGenero.IdLibro);
            return View(libroGenero);
        }

        // POST: LibroGenero/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdLibroGenero,IdLibro,IdGenero,Descripcion")] LibroGenero libroGenero)
        {
            if (id != libroGenero.IdLibroGenero)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(libroGenero);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LibroGeneroExists(libroGenero.IdLibroGenero))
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
            ViewData["IdGenero"] = new SelectList(_context.Genero, "IdGenero", "NombreGenero", libroGenero.IdGenero);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroGenero.IdLibro);
            return View(libroGenero);
        }

        // GET: LibroGenero/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroGenero = await _context.LibroGenero
                .Include(l => l.IdGeneroNavigation)
                .Include(l => l.IdLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroGenero == id);
            if (libroGenero == null)
            {
                return NotFound();
            }

            return View(libroGenero);
        }

        // POST: LibroGenero/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var libroGenero = await _context.LibroGenero.FindAsync(id);
            if (libroGenero != null)
            {
                _context.LibroGenero.Remove(libroGenero);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LibroGeneroExists(long id)
        {
            return _context.LibroGenero.Any(e => e.IdLibroGenero == id);
        }
    }
}
