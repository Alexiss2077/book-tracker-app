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
    [Authorize(Policy = "Permiso:GAM_VER_LOGROS")]
    public class MovimientoPuntosController : Controller
    {
        private readonly BookTrackerContext _context;

        public MovimientoPuntosController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: MovimientoPuntos
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.MovimientoPuntos.Include(m => m.IdLogroNavigation).Include(m => m.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdMovimientoPuntos)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: MovimientoPuntos/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movimientoPuntos = await _context.MovimientoPuntos
                .Include(m => m.IdLogroNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdMovimientoPuntos == id);
            if (movimientoPuntos == null)
            {
                return NotFound();
            }

            return View(movimientoPuntos);
        }

        // GET: MovimientoPuntos/Create
        public IActionResult Create()
        {
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: MovimientoPuntos/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdMovimientoPuntos,IdUsuario,IdLogro,TipoMovimiento,CantidadPuntos,Motivo,FechaMovimiento,Descripcion")] MovimientoPuntos movimientoPuntos)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(movimientoPuntos);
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
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro", movimientoPuntos.IdLogro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", movimientoPuntos.IdUsuario);
            return View(movimientoPuntos);
        }

        // GET: MovimientoPuntos/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movimientoPuntos = await _context.MovimientoPuntos.FindAsync(id);
            if (movimientoPuntos == null)
            {
                return NotFound();
            }
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro", movimientoPuntos.IdLogro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", movimientoPuntos.IdUsuario);
            return View(movimientoPuntos);
        }

        // POST: MovimientoPuntos/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdMovimientoPuntos,IdUsuario,IdLogro,TipoMovimiento,CantidadPuntos,Motivo,FechaMovimiento,Descripcion")] MovimientoPuntos movimientoPuntos)
        {
            if (id != movimientoPuntos.IdMovimientoPuntos)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(movimientoPuntos);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MovimientoPuntosExists(movimientoPuntos.IdMovimientoPuntos))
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
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro", movimientoPuntos.IdLogro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", movimientoPuntos.IdUsuario);
            return View(movimientoPuntos);
        }

        // GET: MovimientoPuntos/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movimientoPuntos = await _context.MovimientoPuntos
                .Include(m => m.IdLogroNavigation)
                .Include(m => m.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdMovimientoPuntos == id);
            if (movimientoPuntos == null)
            {
                return NotFound();
            }

            return View(movimientoPuntos);
        }

        // POST: MovimientoPuntos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var movimientoPuntos = await _context.MovimientoPuntos.FindAsync(id);
            if (movimientoPuntos != null)
            {
                _context.MovimientoPuntos.Remove(movimientoPuntos);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MovimientoPuntosExists(long id)
        {
            return _context.MovimientoPuntos.Any(e => e.IdMovimientoPuntos == id);
        }
    }
}
