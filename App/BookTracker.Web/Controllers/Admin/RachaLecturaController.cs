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
    [Authorize(Policy = "Permiso:HAB_GESTION_METAS")]
    public class RachaLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public RachaLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: RachaLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.RachaLectura.Include(r => r.IdHabitoLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdRachaLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: RachaLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rachaLectura = await _context.RachaLectura
                .Include(r => r.IdHabitoLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdRachaLectura == id);
            if (rachaLectura == null)
            {
                return NotFound();
            }

            return View(rachaLectura);
        }

        // GET: RachaLectura/Create
        public IActionResult Create()
        {
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito");
            return View();
        }

        // POST: RachaLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdRachaLectura,IdHabitoLectura,FechaInicioRacha,FechaFinRacha,DiasConsecutivos,EsRachaActual,Descripcion")] RachaLectura rachaLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(rachaLectura);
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
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", rachaLectura.IdHabitoLectura);
            return View(rachaLectura);
        }

        // GET: RachaLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rachaLectura = await _context.RachaLectura.FindAsync(id);
            if (rachaLectura == null)
            {
                return NotFound();
            }
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", rachaLectura.IdHabitoLectura);
            return View(rachaLectura);
        }

        // POST: RachaLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdRachaLectura,IdHabitoLectura,FechaInicioRacha,FechaFinRacha,DiasConsecutivos,EsRachaActual,Descripcion")] RachaLectura rachaLectura)
        {
            if (id != rachaLectura.IdRachaLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(rachaLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RachaLecturaExists(rachaLectura.IdRachaLectura))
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
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", rachaLectura.IdHabitoLectura);
            return View(rachaLectura);
        }

        // GET: RachaLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rachaLectura = await _context.RachaLectura
                .Include(r => r.IdHabitoLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdRachaLectura == id);
            if (rachaLectura == null)
            {
                return NotFound();
            }

            return View(rachaLectura);
        }

        // POST: RachaLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var rachaLectura = await _context.RachaLectura.FindAsync(id);
            if (rachaLectura != null)
            {
                _context.RachaLectura.Remove(rachaLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RachaLecturaExists(long id)
        {
            return _context.RachaLectura.Any(e => e.IdRachaLectura == id);
        }
    }
}
