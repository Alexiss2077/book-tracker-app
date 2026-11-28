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
    [Authorize(Policy = "Permiso:AUD_CONSULTAR_BITACORA")]
    public class EstadisticaDiariaController : Controller
    {
        private readonly BookTrackerContext _context;

        public EstadisticaDiariaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: EstadisticaDiaria
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.EstadisticaDiaria.Include(e => e.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdEstadisticaDiaria)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: EstadisticaDiaria/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadisticaDiaria = await _context.EstadisticaDiaria
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdEstadisticaDiaria == id);
            if (estadisticaDiaria == null)
            {
                return NotFound();
            }

            return View(estadisticaDiaria);
        }

        // GET: EstadisticaDiaria/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: EstadisticaDiaria/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdEstadisticaDiaria,IdUsuario,FechaEstadistica,MinutosLeidos,PaginasLeidas,SesionesCompletadas,Descripcion")] EstadisticaDiaria estadisticaDiaria)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(estadisticaDiaria);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", estadisticaDiaria.IdUsuario);
            return View(estadisticaDiaria);
        }

        // GET: EstadisticaDiaria/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadisticaDiaria = await _context.EstadisticaDiaria.FindAsync(id);
            if (estadisticaDiaria == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", estadisticaDiaria.IdUsuario);
            return View(estadisticaDiaria);
        }

        // POST: EstadisticaDiaria/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdEstadisticaDiaria,IdUsuario,FechaEstadistica,MinutosLeidos,PaginasLeidas,SesionesCompletadas,Descripcion")] EstadisticaDiaria estadisticaDiaria)
        {
            if (id != estadisticaDiaria.IdEstadisticaDiaria)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(estadisticaDiaria);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EstadisticaDiariaExists(estadisticaDiaria.IdEstadisticaDiaria))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", estadisticaDiaria.IdUsuario);
            return View(estadisticaDiaria);
        }

        // GET: EstadisticaDiaria/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadisticaDiaria = await _context.EstadisticaDiaria
                .Include(e => e.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdEstadisticaDiaria == id);
            if (estadisticaDiaria == null)
            {
                return NotFound();
            }

            return View(estadisticaDiaria);
        }

        // POST: EstadisticaDiaria/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var estadisticaDiaria = await _context.EstadisticaDiaria.FindAsync(id);
            if (estadisticaDiaria != null)
            {
                _context.EstadisticaDiaria.Remove(estadisticaDiaria);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EstadisticaDiariaExists(long id)
        {
            return _context.EstadisticaDiaria.Any(e => e.IdEstadisticaDiaria == id);
        }
    }
}
