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
    [Authorize(Policy = "Permiso:CLU_MODERAR_FORO")]
    public class LibroClubController : Controller
    {
        private readonly BookTrackerContext _context;

        public LibroClubController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: LibroClub
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.LibroClub.Include(l => l.IdClubLecturaNavigation).Include(l => l.IdLibroNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdLibroClub)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: LibroClub/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroClub = await _context.LibroClub
                .Include(l => l.IdClubLecturaNavigation)
                .Include(l => l.IdLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroClub == id);
            if (libroClub == null)
            {
                return NotFound();
            }

            return View(libroClub);
        }

        // GET: LibroClub/Create
        public IActionResult Create()
        {
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub");
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal");
            return View();
        }

        // POST: LibroClub/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdLibroClub,IdClubLectura,IdLibro,FechaInicioLectura,FechaFinLectura,EstadoLecturaClub,Descripcion")] LibroClub libroClub)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(libroClub);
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", libroClub.IdClubLectura);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroClub.IdLibro);
            return View(libroClub);
        }

        // GET: LibroClub/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroClub = await _context.LibroClub.FindAsync(id);
            if (libroClub == null)
            {
                return NotFound();
            }
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", libroClub.IdClubLectura);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroClub.IdLibro);
            return View(libroClub);
        }

        // POST: LibroClub/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdLibroClub,IdClubLectura,IdLibro,FechaInicioLectura,FechaFinLectura,EstadoLecturaClub,Descripcion")] LibroClub libroClub)
        {
            if (id != libroClub.IdLibroClub)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(libroClub);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LibroClubExists(libroClub.IdLibroClub))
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
            ViewData["IdClubLectura"] = new SelectList(_context.ClubLectura, "IdClubLectura", "NombreClub", libroClub.IdClubLectura);
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", libroClub.IdLibro);
            return View(libroClub);
        }

        // GET: LibroClub/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var libroClub = await _context.LibroClub
                .Include(l => l.IdClubLecturaNavigation)
                .Include(l => l.IdLibroNavigation)
                .FirstOrDefaultAsync(m => m.IdLibroClub == id);
            if (libroClub == null)
            {
                return NotFound();
            }

            return View(libroClub);
        }

        // POST: LibroClub/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var libroClub = await _context.LibroClub.FindAsync(id);
            if (libroClub != null)
            {
                _context.LibroClub.Remove(libroClub);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LibroClubExists(long id)
        {
            return _context.LibroClub.Any(e => e.IdLibroClub == id);
        }
    }
}
