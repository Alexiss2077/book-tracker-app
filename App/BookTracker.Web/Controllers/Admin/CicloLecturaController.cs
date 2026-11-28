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
    [Authorize(Policy = "Permiso:LEC_REGISTRAR_SESION")]
    public class CicloLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public CicloLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: CicloLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.CicloLectura.Include(c => c.IdEjemplarUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdCicloLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: CicloLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cicloLectura = await _context.CicloLectura
                .Include(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdCicloLectura == id);
            if (cicloLectura == null)
            {
                return NotFound();
            }

            return View(cicloLectura);
        }

        // GET: CicloLectura/Create
        public IActionResult Create()
        {
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion");
            return View();
        }

        // POST: CicloLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdCicloLectura,IdEjemplarUsuario,NumeroLectura,FechaInicio,FechaFin,EstadoCiclo,Descripcion")] CicloLectura cicloLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(cicloLectura);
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", cicloLectura.IdEjemplarUsuario);
            return View(cicloLectura);
        }

        // GET: CicloLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cicloLectura = await _context.CicloLectura.FindAsync(id);
            if (cicloLectura == null)
            {
                return NotFound();
            }
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", cicloLectura.IdEjemplarUsuario);
            return View(cicloLectura);
        }

        // POST: CicloLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdCicloLectura,IdEjemplarUsuario,NumeroLectura,FechaInicio,FechaFin,EstadoCiclo,Descripcion")] CicloLectura cicloLectura)
        {
            if (id != cicloLectura.IdCicloLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(cicloLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CicloLecturaExists(cicloLectura.IdCicloLectura))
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
            ViewData["IdEjemplarUsuario"] = new SelectList(_context.EjemplarUsuario, "IdEjemplarUsuario", "Descripcion", cicloLectura.IdEjemplarUsuario);
            return View(cicloLectura);
        }

        // GET: CicloLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cicloLectura = await _context.CicloLectura
                .Include(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdCicloLectura == id);
            if (cicloLectura == null)
            {
                return NotFound();
            }

            return View(cicloLectura);
        }

        // POST: CicloLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var cicloLectura = await _context.CicloLectura.FindAsync(id);
            if (cicloLectura != null)
            {
                _context.CicloLectura.Remove(cicloLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CicloLecturaExists(long id)
        {
            return _context.CicloLectura.Any(e => e.IdCicloLectura == id);
        }
    }
}
