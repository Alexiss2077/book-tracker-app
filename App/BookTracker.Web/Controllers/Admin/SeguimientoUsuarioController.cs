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
    public class SeguimientoUsuarioController : Controller
    {
        private readonly BookTrackerContext _context;

        public SeguimientoUsuarioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: SeguimientoUsuario
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.SeguimientoUsuario.Include(s => s.IdUsuarioSeguidoNavigation).Include(s => s.IdUsuarioSeguidorNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdSeguimientoUsuario)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: SeguimientoUsuario/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var seguimientoUsuario = await _context.SeguimientoUsuario
                .Include(s => s.IdUsuarioSeguidoNavigation)
                .Include(s => s.IdUsuarioSeguidorNavigation)
                .FirstOrDefaultAsync(m => m.IdSeguimientoUsuario == id);
            if (seguimientoUsuario == null)
            {
                return NotFound();
            }

            return View(seguimientoUsuario);
        }

        // GET: SeguimientoUsuario/Create
        public IActionResult Create()
        {
            ViewData["IdUsuarioSeguido"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            ViewData["IdUsuarioSeguidor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: SeguimientoUsuario/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdSeguimientoUsuario,IdUsuarioSeguidor,IdUsuarioSeguido,FechaSeguimiento,Descripcion")] SeguimientoUsuario seguimientoUsuario)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(seguimientoUsuario);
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
            ViewData["IdUsuarioSeguido"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", seguimientoUsuario.IdUsuarioSeguido);
            ViewData["IdUsuarioSeguidor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", seguimientoUsuario.IdUsuarioSeguidor);
            return View(seguimientoUsuario);
        }

        // GET: SeguimientoUsuario/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var seguimientoUsuario = await _context.SeguimientoUsuario.FindAsync(id);
            if (seguimientoUsuario == null)
            {
                return NotFound();
            }
            ViewData["IdUsuarioSeguido"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", seguimientoUsuario.IdUsuarioSeguido);
            ViewData["IdUsuarioSeguidor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", seguimientoUsuario.IdUsuarioSeguidor);
            return View(seguimientoUsuario);
        }

        // POST: SeguimientoUsuario/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdSeguimientoUsuario,IdUsuarioSeguidor,IdUsuarioSeguido,FechaSeguimiento,Descripcion")] SeguimientoUsuario seguimientoUsuario)
        {
            if (id != seguimientoUsuario.IdSeguimientoUsuario)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(seguimientoUsuario);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SeguimientoUsuarioExists(seguimientoUsuario.IdSeguimientoUsuario))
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
            ViewData["IdUsuarioSeguido"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", seguimientoUsuario.IdUsuarioSeguido);
            ViewData["IdUsuarioSeguidor"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", seguimientoUsuario.IdUsuarioSeguidor);
            return View(seguimientoUsuario);
        }

        // GET: SeguimientoUsuario/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var seguimientoUsuario = await _context.SeguimientoUsuario
                .Include(s => s.IdUsuarioSeguidoNavigation)
                .Include(s => s.IdUsuarioSeguidorNavigation)
                .FirstOrDefaultAsync(m => m.IdSeguimientoUsuario == id);
            if (seguimientoUsuario == null)
            {
                return NotFound();
            }

            return View(seguimientoUsuario);
        }

        // POST: SeguimientoUsuario/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var seguimientoUsuario = await _context.SeguimientoUsuario.FindAsync(id);
            if (seguimientoUsuario != null)
            {
                _context.SeguimientoUsuario.Remove(seguimientoUsuario);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SeguimientoUsuarioExists(long id)
        {
            return _context.SeguimientoUsuario.Any(e => e.IdSeguimientoUsuario == id);
        }
    }
}
