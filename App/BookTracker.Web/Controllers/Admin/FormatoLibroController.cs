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
    public class FormatoLibroController : Controller
    {
        private readonly BookTrackerContext _context;

        public FormatoLibroController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: FormatoLibro
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.FormatoLibro;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdFormatoLibro)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: FormatoLibro/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var formatoLibro = await _context.FormatoLibro
                .FirstOrDefaultAsync(m => m.IdFormatoLibro == id);
            if (formatoLibro == null)
            {
                return NotFound();
            }

            return View(formatoLibro);
        }

        // GET: FormatoLibro/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: FormatoLibro/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdFormatoLibro,CodigoFormato,NombreFormato,Descripcion")] FormatoLibro formatoLibro)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(formatoLibro);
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
            return View(formatoLibro);
        }

        // GET: FormatoLibro/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var formatoLibro = await _context.FormatoLibro.FindAsync(id);
            if (formatoLibro == null)
            {
                return NotFound();
            }
            return View(formatoLibro);
        }

        // POST: FormatoLibro/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdFormatoLibro,CodigoFormato,NombreFormato,Descripcion")] FormatoLibro formatoLibro)
        {
            if (id != formatoLibro.IdFormatoLibro)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(formatoLibro);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FormatoLibroExists(formatoLibro.IdFormatoLibro))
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
            return View(formatoLibro);
        }

        // GET: FormatoLibro/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var formatoLibro = await _context.FormatoLibro
                .FirstOrDefaultAsync(m => m.IdFormatoLibro == id);
            if (formatoLibro == null)
            {
                return NotFound();
            }

            return View(formatoLibro);
        }

        // POST: FormatoLibro/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var formatoLibro = await _context.FormatoLibro.FindAsync(id);
            if (formatoLibro != null)
            {
                _context.FormatoLibro.Remove(formatoLibro);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool FormatoLibroExists(long id)
        {
            return _context.FormatoLibro.Any(e => e.IdFormatoLibro == id);
        }
    }
}
