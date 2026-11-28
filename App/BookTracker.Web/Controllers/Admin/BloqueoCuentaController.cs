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
    [Authorize(Policy = "Permiso:SEC_DESBLOQUEO_CUENTA")]
    public class BloqueoCuentaController : Controller
    {
        private readonly BookTrackerContext _context;

        public BloqueoCuentaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: BloqueoCuenta
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.BloqueoCuenta.Include(b => b.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdBloqueoCuenta)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: BloqueoCuenta/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bloqueoCuenta = await _context.BloqueoCuenta
                .Include(b => b.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdBloqueoCuenta == id);
            if (bloqueoCuenta == null)
            {
                return NotFound();
            }

            return View(bloqueoCuenta);
        }

        // GET: BloqueoCuenta/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: BloqueoCuenta/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdBloqueoCuenta,IdUsuario,TipoBloqueo,Motivo,FechaInicio,FechaDesbloqueo,Descripcion")] BloqueoCuenta bloqueoCuenta)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(bloqueoCuenta);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", bloqueoCuenta.IdUsuario);
            return View(bloqueoCuenta);
        }

        // GET: BloqueoCuenta/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bloqueoCuenta = await _context.BloqueoCuenta.FindAsync(id);
            if (bloqueoCuenta == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", bloqueoCuenta.IdUsuario);
            return View(bloqueoCuenta);
        }

        // POST: BloqueoCuenta/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdBloqueoCuenta,IdUsuario,TipoBloqueo,Motivo,FechaInicio,FechaDesbloqueo,Descripcion")] BloqueoCuenta bloqueoCuenta)
        {
            if (id != bloqueoCuenta.IdBloqueoCuenta)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(bloqueoCuenta);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BloqueoCuentaExists(bloqueoCuenta.IdBloqueoCuenta))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", bloqueoCuenta.IdUsuario);
            return View(bloqueoCuenta);
        }

        // GET: BloqueoCuenta/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bloqueoCuenta = await _context.BloqueoCuenta
                .Include(b => b.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdBloqueoCuenta == id);
            if (bloqueoCuenta == null)
            {
                return NotFound();
            }

            return View(bloqueoCuenta);
        }

        // POST: BloqueoCuenta/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var bloqueoCuenta = await _context.BloqueoCuenta.FindAsync(id);
            if (bloqueoCuenta != null)
            {
                _context.BloqueoCuenta.Remove(bloqueoCuenta);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool BloqueoCuentaExists(long id)
        {
            return _context.BloqueoCuenta.Any(e => e.IdBloqueoCuenta == id);
        }
    }
}
