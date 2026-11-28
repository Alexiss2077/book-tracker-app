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
    public class RetoLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public RetoLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: RetoLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.RetoLectura.Include(r => r.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdRetoLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: RetoLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var retoLectura = await _context.RetoLectura
                .Include(r => r.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdRetoLectura == id);
            if (retoLectura == null)
            {
                return NotFound();
            }

            return View(retoLectura);
        }

        // GET: RetoLectura/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: RetoLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdRetoLectura,IdUsuario,NombreReto,MetaLibros,FechaInicio,FechaFin,Descripcion")] RetoLectura retoLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(retoLectura);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", retoLectura.IdUsuario);
            return View(retoLectura);
        }

        // GET: RetoLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var retoLectura = await _context.RetoLectura.FindAsync(id);
            if (retoLectura == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", retoLectura.IdUsuario);
            return View(retoLectura);
        }

        // POST: RetoLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdRetoLectura,IdUsuario,NombreReto,MetaLibros,FechaInicio,FechaFin,Descripcion")] RetoLectura retoLectura)
        {
            if (id != retoLectura.IdRetoLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(retoLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RetoLecturaExists(retoLectura.IdRetoLectura))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", retoLectura.IdUsuario);
            return View(retoLectura);
        }

        // GET: RetoLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var retoLectura = await _context.RetoLectura
                .Include(r => r.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdRetoLectura == id);
            if (retoLectura == null)
            {
                return NotFound();
            }

            return View(retoLectura);
        }

        // POST: RetoLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var retoLectura = await _context.RetoLectura.FindAsync(id);
            if (retoLectura != null)
            {
                _context.RetoLectura.Remove(retoLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RetoLecturaExists(long id)
        {
            return _context.RetoLectura.Any(e => e.IdRetoLectura == id);
        }
    }
}
