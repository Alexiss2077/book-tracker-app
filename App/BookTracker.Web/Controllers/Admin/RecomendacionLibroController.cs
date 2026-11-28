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
    public class RecomendacionLibroController : Controller
    {
        private readonly BookTrackerContext _context;

        public RecomendacionLibroController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: RecomendacionLibro
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.RecomendacionLibro.Include(r => r.IdLibroNavigation).Include(r => r.IdUsuarioEmisorNavigation).Include(r => r.IdUsuarioReceptorNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdRecomendacionLibro)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: RecomendacionLibro/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var recomendacionLibro = await _context.RecomendacionLibro
                .Include(r => r.IdLibroNavigation)
                .Include(r => r.IdUsuarioEmisorNavigation)
                .Include(r => r.IdUsuarioReceptorNavigation)
                .FirstOrDefaultAsync(m => m.IdRecomendacionLibro == id);
            if (recomendacionLibro == null)
            {
                return NotFound();
            }

            return View(recomendacionLibro);
        }

        // GET: RecomendacionLibro/Create
        public IActionResult Create()
        {
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal");
            ViewData["IdUsuarioEmisor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            ViewData["IdUsuarioReceptor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: RecomendacionLibro/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdRecomendacionLibro,IdUsuarioEmisor,IdUsuarioReceptor,IdLibro,MensajeRecomendacion,Vista,FechaRecomendacion,Descripcion")] RecomendacionLibro recomendacionLibro)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(recomendacionLibro);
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
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", recomendacionLibro.IdLibro);
            ViewData["IdUsuarioEmisor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", recomendacionLibro.IdUsuarioEmisor);
            ViewData["IdUsuarioReceptor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", recomendacionLibro.IdUsuarioReceptor);
            return View(recomendacionLibro);
        }

        // GET: RecomendacionLibro/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var recomendacionLibro = await _context.RecomendacionLibro.FindAsync(id);
            if (recomendacionLibro == null)
            {
                return NotFound();
            }
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", recomendacionLibro.IdLibro);
            ViewData["IdUsuarioEmisor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", recomendacionLibro.IdUsuarioEmisor);
            ViewData["IdUsuarioReceptor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", recomendacionLibro.IdUsuarioReceptor);
            return View(recomendacionLibro);
        }

        // POST: RecomendacionLibro/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdRecomendacionLibro,IdUsuarioEmisor,IdUsuarioReceptor,IdLibro,MensajeRecomendacion,Vista,FechaRecomendacion,Descripcion")] RecomendacionLibro recomendacionLibro)
        {
            if (id != recomendacionLibro.IdRecomendacionLibro)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(recomendacionLibro);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RecomendacionLibroExists(recomendacionLibro.IdRecomendacionLibro))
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
            ViewData["IdLibro"] = new SelectList(_context.Libro, "IdLibro", "TituloOriginal", recomendacionLibro.IdLibro);
            ViewData["IdUsuarioEmisor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", recomendacionLibro.IdUsuarioEmisor);
            ViewData["IdUsuarioReceptor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", recomendacionLibro.IdUsuarioReceptor);
            return View(recomendacionLibro);
        }

        // GET: RecomendacionLibro/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var recomendacionLibro = await _context.RecomendacionLibro
                .Include(r => r.IdLibroNavigation)
                .Include(r => r.IdUsuarioEmisorNavigation)
                .Include(r => r.IdUsuarioReceptorNavigation)
                .FirstOrDefaultAsync(m => m.IdRecomendacionLibro == id);
            if (recomendacionLibro == null)
            {
                return NotFound();
            }

            return View(recomendacionLibro);
        }

        // POST: RecomendacionLibro/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var recomendacionLibro = await _context.RecomendacionLibro.FindAsync(id);
            if (recomendacionLibro != null)
            {
                _context.RecomendacionLibro.Remove(recomendacionLibro);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RecomendacionLibroExists(long id)
        {
            return _context.RecomendacionLibro.Any(e => e.IdRecomendacionLibro == id);
        }
    }
}
