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
    [Authorize(Policy = "Permiso:ARCO_RESOLVER")]
    public class PreferenciaUsuarioController : Controller
    {
        private readonly BookTrackerContext _context;

        public PreferenciaUsuarioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: PreferenciaUsuario
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.PreferenciaUsuario.Include(p => p.IdIdiomaNavigation).Include(p => p.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdPreferenciaUsuario)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: PreferenciaUsuario/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var preferenciaUsuario = await _context.PreferenciaUsuario
                .Include(p => p.IdIdiomaNavigation)
                .Include(p => p.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdPreferenciaUsuario == id);
            if (preferenciaUsuario == null)
            {
                return NotFound();
            }

            return View(preferenciaUsuario);
        }

        // GET: PreferenciaUsuario/Create
        public IActionResult Create()
        {
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: PreferenciaUsuario/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPreferenciaUsuario,IdUsuario,IdIdioma,ZonaHoraria,TemaVisual,VisibilidadPerfil,Descripcion")] PreferenciaUsuario preferenciaUsuario)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(preferenciaUsuario);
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
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma", preferenciaUsuario.IdIdioma);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", preferenciaUsuario.IdUsuario);
            return View(preferenciaUsuario);
        }

        // GET: PreferenciaUsuario/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var preferenciaUsuario = await _context.PreferenciaUsuario.FindAsync(id);
            if (preferenciaUsuario == null)
            {
                return NotFound();
            }
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma", preferenciaUsuario.IdIdioma);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", preferenciaUsuario.IdUsuario);
            return View(preferenciaUsuario);
        }

        // POST: PreferenciaUsuario/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdPreferenciaUsuario,IdUsuario,IdIdioma,ZonaHoraria,TemaVisual,VisibilidadPerfil,Descripcion")] PreferenciaUsuario preferenciaUsuario)
        {
            if (id != preferenciaUsuario.IdPreferenciaUsuario)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(preferenciaUsuario);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PreferenciaUsuarioExists(preferenciaUsuario.IdPreferenciaUsuario))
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
            ViewData["IdIdioma"] = new SelectList(_context.Idioma, "IdIdioma", "NombreIdioma", preferenciaUsuario.IdIdioma);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", preferenciaUsuario.IdUsuario);
            return View(preferenciaUsuario);
        }

        // GET: PreferenciaUsuario/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var preferenciaUsuario = await _context.PreferenciaUsuario
                .Include(p => p.IdIdiomaNavigation)
                .Include(p => p.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdPreferenciaUsuario == id);
            if (preferenciaUsuario == null)
            {
                return NotFound();
            }

            return View(preferenciaUsuario);
        }

        // POST: PreferenciaUsuario/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var preferenciaUsuario = await _context.PreferenciaUsuario.FindAsync(id);
            if (preferenciaUsuario != null)
            {
                _context.PreferenciaUsuario.Remove(preferenciaUsuario);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PreferenciaUsuarioExists(long id)
        {
            return _context.PreferenciaUsuario.Any(e => e.IdPreferenciaUsuario == id);
        }
    }
}
