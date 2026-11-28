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
    public class LogroUsuarioController : Controller
    {
        private readonly BookTrackerContext _context;

        public LogroUsuarioController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: LogroUsuario
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.LogroUsuario.Include(l => l.IdLogroNavigation).Include(l => l.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdLogroUsuario)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: LogroUsuario/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var logroUsuario = await _context.LogroUsuario
                .Include(l => l.IdLogroNavigation)
                .Include(l => l.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdLogroUsuario == id);
            if (logroUsuario == null)
            {
                return NotFound();
            }

            return View(logroUsuario);
        }

        // GET: LogroUsuario/Create
        public IActionResult Create()
        {
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro");
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: LogroUsuario/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdLogroUsuario,IdLogro,IdUsuario,FechaObtencion,Descripcion")] LogroUsuario logroUsuario)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(logroUsuario);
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
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro", logroUsuario.IdLogro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", logroUsuario.IdUsuario);
            return View(logroUsuario);
        }

        // GET: LogroUsuario/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var logroUsuario = await _context.LogroUsuario.FindAsync(id);
            if (logroUsuario == null)
            {
                return NotFound();
            }
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro", logroUsuario.IdLogro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", logroUsuario.IdUsuario);
            return View(logroUsuario);
        }

        // POST: LogroUsuario/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdLogroUsuario,IdLogro,IdUsuario,FechaObtencion,Descripcion")] LogroUsuario logroUsuario)
        {
            if (id != logroUsuario.IdLogroUsuario)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(logroUsuario);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LogroUsuarioExists(logroUsuario.IdLogroUsuario))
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
            ViewData["IdLogro"] = new SelectList(_context.Logro, "IdLogro", "NombreLogro", logroUsuario.IdLogro);
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", logroUsuario.IdUsuario);
            return View(logroUsuario);
        }

        // GET: LogroUsuario/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var logroUsuario = await _context.LogroUsuario
                .Include(l => l.IdLogroNavigation)
                .Include(l => l.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdLogroUsuario == id);
            if (logroUsuario == null)
            {
                return NotFound();
            }

            return View(logroUsuario);
        }

        // POST: LogroUsuario/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var logroUsuario = await _context.LogroUsuario.FindAsync(id);
            if (logroUsuario != null)
            {
                _context.LogroUsuario.Remove(logroUsuario);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LogroUsuarioExists(long id)
        {
            return _context.LogroUsuario.Any(e => e.IdLogroUsuario == id);
        }
    }
}
