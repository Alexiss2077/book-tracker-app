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
    public class EdicionController : Controller
    {
        private readonly BookTrackerContext _context;

        public EdicionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: Edicion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.Edicion.Include(e => e.IdEditorialNavigation).Include(e => e.IdFormatoLibroNavigation).Include(e => e.IdIdiomaNavigation).Include(e => e.IdLibroNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdEdicion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: Edicion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var edicion = await _context.Edicion
                .Include(e => e.IdEditorialNavigation)
                .Include(e => e.IdFormatoLibroNavigation)
                .Include(e => e.IdIdiomaNavigation)
                .Include(e => e.IdLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdEdicion == id);
            if (edicion == null)
            {
                return NotFound();
            }

            return View(edicion);
        }

        // GET: Edicion/Create
        public IActionResult Create()
        {
            ViewData["IdEditorial"] = new SelectList(_context.Editorial, "IdEditorial", "NombreEditorial");
            ViewData["IdFormatoLibro"] = new SelectList(_context.FormatoLibro, "IdFormatoLibro", "NombreFormato");
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma");
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal");
            return View();
        }

        // POST: Edicion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdEdicion,IdLibro,IdEditorial,IdIdioma,IdFormatoLibro,Isbn10,Isbn13,AnioEdicion,NumeroPaginas,UrlPortada,Descripcion")] Edicion edicion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(edicion);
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
            ViewData["IdEditorial"] = new SelectList(_context.Editorial, "IdEditorial", "NombreEditorial", edicion.IdEditorial);
            ViewData["IdFormatoLibro"] = new SelectList(_context.FormatoLibro, "IdFormatoLibro", "NombreFormato", edicion.IdFormatoLibro);
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma", edicion.IdIdioma);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", edicion.IdLibro);
            return View(edicion);
        }

        // GET: Edicion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var edicion = await _context.Edicion.FindAsync(id);
            if (edicion == null)
            {
                return NotFound();
            }
            ViewData["IdEditorial"] = new SelectList(_context.Editorial, "IdEditorial", "NombreEditorial", edicion.IdEditorial);
            ViewData["IdFormatoLibro"] = new SelectList(_context.FormatoLibro, "IdFormatoLibro", "NombreFormato", edicion.IdFormatoLibro);
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma", edicion.IdIdioma);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", edicion.IdLibro);
            return View(edicion);
        }

        // POST: Edicion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdEdicion,IdLibro,IdEditorial,IdIdioma,IdFormatoLibro,Isbn10,Isbn13,AnioEdicion,NumeroPaginas,UrlPortada,Descripcion")] Edicion edicion)
        {
            if (id != edicion.IdEdicion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(edicion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EdicionExists(edicion.IdEdicion))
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
            ViewData["IdEditorial"] = new SelectList(_context.Editorial, "IdEditorial", "NombreEditorial", edicion.IdEditorial);
            ViewData["IdFormatoLibro"] = new SelectList(_context.FormatoLibro, "IdFormatoLibro", "NombreFormato", edicion.IdFormatoLibro);
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma", edicion.IdIdioma);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", edicion.IdLibro);
            return View(edicion);
        }

        // GET: Edicion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var edicion = await _context.Edicion
                .Include(e => e.IdEditorialNavigation)
                .Include(e => e.IdFormatoLibroNavigation)
                .Include(e => e.IdIdiomaNavigation)
                .Include(e => e.IdLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdEdicion == id);
            if (edicion == null)
            {
                return NotFound();
            }

            return View(edicion);
        }

        // POST: Edicion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var edicion = await _context.Edicion.FindAsync(id);
            if (edicion != null)
            {
                _context.Edicion.Remove(edicion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EdicionExists(long id)
        {
            return _context.Edicion.Any(e => e.IdEdicion == id);
        }
    }
}
