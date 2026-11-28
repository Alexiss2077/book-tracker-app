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
    [Authorize(Policy = "Permiso:BIB_GESTION_PROPIA")]
    public class EstadoLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public EstadoLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: EstadoLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.EstadoLectura;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdEstadoLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: EstadoLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadoLectura = await _context.EstadoLectura
                .FirstOrDefaultAsync(m => m.IdEstadoLectura == id);
            if (estadoLectura == null)
            {
                return NotFound();
            }

            return View(estadoLectura);
        }

        // GET: EstadoLectura/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: EstadoLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdEstadoLectura,CodigoEstado,NombreEstado,Descripcion")] EstadoLectura estadoLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(estadoLectura);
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
            return View(estadoLectura);
        }

        // GET: EstadoLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadoLectura = await _context.EstadoLectura.FindAsync(id);
            if (estadoLectura == null)
            {
                return NotFound();
            }
            return View(estadoLectura);
        }

        // POST: EstadoLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdEstadoLectura,CodigoEstado,NombreEstado,Descripcion")] EstadoLectura estadoLectura)
        {
            if (id != estadoLectura.IdEstadoLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(estadoLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EstadoLecturaExists(estadoLectura.IdEstadoLectura))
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
            return View(estadoLectura);
        }

        // GET: EstadoLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var estadoLectura = await _context.EstadoLectura
                .FirstOrDefaultAsync(m => m.IdEstadoLectura == id);
            if (estadoLectura == null)
            {
                return NotFound();
            }

            return View(estadoLectura);
        }

        // POST: EstadoLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var estadoLectura = await _context.EstadoLectura.FindAsync(id);
            if (estadoLectura != null)
            {
                _context.EstadoLectura.Remove(estadoLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EstadoLecturaExists(long id)
        {
            return _context.EstadoLectura.Any(e => e.IdEstadoLectura == id);
        }
    }
}
