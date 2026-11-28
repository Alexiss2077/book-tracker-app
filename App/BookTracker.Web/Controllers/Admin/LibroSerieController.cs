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
    public class LibroSerieController : Controller
    {
        private readonly BookTrackerContext _context;

        public LibroSerieController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: LibroSerie
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.LibroSerie.Include(l => l.IdLibroNavigation).Include(l => l.IdSerieLibroNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdLibroSerie)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: LibroSerie/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroSerie = await _context.LibroSerie
                .Include(l => l.IdLibroNavigation)
                .Include(l => l.IdSerieLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroSerie == id);
            if (libroSerie == null)
            {
                return NotFound();
            }

            return View(libroSerie);
        }

        // GET: LibroSerie/Create
        public IActionResult Create()
        {
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal");
            ViewData["IdSerieLibro"] = new SelectList(_context.SerieLibro, "IdSerieLibro", "NombreSerie");
            return View();
        }

        // POST: LibroSerie/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdLibroSerie,IdLibro,IdSerieLibro,NumeroVolumen,Descripcion")] LibroSerie libroSerie)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(libroSerie);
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
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroSerie.IdLibro);
            ViewData["IdSerieLibro"] = new SelectList(_context.SerieLibro, "IdSerieLibro", "NombreSerie", libroSerie.IdSerieLibro);
            return View(libroSerie);
        }

        // GET: LibroSerie/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroSerie = await _context.LibroSerie.FindAsync(id);
            if (libroSerie == null)
            {
                return NotFound();
            }
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroSerie.IdLibro);
            ViewData["IdSerieLibro"] = new SelectList(_context.SerieLibro, "IdSerieLibro", "NombreSerie", libroSerie.IdSerieLibro);
            return View(libroSerie);
        }

        // POST: LibroSerie/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdLibroSerie,IdLibro,IdSerieLibro,NumeroVolumen,Descripcion")] LibroSerie libroSerie)
        {
            if (id != libroSerie.IdLibroSerie)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(libroSerie);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LibroSerieExists(libroSerie.IdLibroSerie))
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
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroSerie.IdLibro);
            ViewData["IdSerieLibro"] = new SelectList(_context.SerieLibro, "IdSerieLibro", "NombreSerie", libroSerie.IdSerieLibro);
            return View(libroSerie);
        }

        // GET: LibroSerie/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroSerie = await _context.LibroSerie
                .Include(l => l.IdLibroNavigation)
                .Include(l => l.IdSerieLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroSerie == id);
            if (libroSerie == null)
            {
                return NotFound();
            }

            return View(libroSerie);
        }

        // POST: LibroSerie/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var libroSerie = await _context.LibroSerie.FindAsync(id);
            if (libroSerie != null)
            {
                _context.LibroSerie.Remove(libroSerie);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LibroSerieExists(long id)
        {
            return _context.LibroSerie.Any(e => e.IdLibroSerie == id);
        }
    }
}
