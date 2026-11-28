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
    public class HabitoProgramacionController : Controller
    {
        private readonly BookTrackerContext _context;

        public HabitoProgramacionController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: HabitoProgramacion
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.HabitoProgramacion.Include(h => h.IdHabitoLecturaNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdHabitoProgramacion)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: HabitoProgramacion/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var habitoProgramacion = await _context.HabitoProgramacion
                .Include(h => h.IdHabitoLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdHabitoProgramacion == id);
            if (habitoProgramacion == null)
            {
                return NotFound();
            }

            return View(habitoProgramacion);
        }

        // GET: HabitoProgramacion/Create
        public IActionResult Create()
        {
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito");
            return View();
        }

        // POST: HabitoProgramacion/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdHabitoProgramacion,IdHabitoLectura,DiaSemana,HoraProgramada,Descripcion")] HabitoProgramacion habitoProgramacion)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(habitoProgramacion);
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
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", habitoProgramacion.IdHabitoLectura);
            return View(habitoProgramacion);
        }

        // GET: HabitoProgramacion/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var habitoProgramacion = await _context.HabitoProgramacion.FindAsync(id);
            if (habitoProgramacion == null)
            {
                return NotFound();
            }
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", habitoProgramacion.IdHabitoLectura);
            return View(habitoProgramacion);
        }

        // POST: HabitoProgramacion/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdHabitoProgramacion,IdHabitoLectura,DiaSemana,HoraProgramada,Descripcion")] HabitoProgramacion habitoProgramacion)
        {
            if (id != habitoProgramacion.IdHabitoProgramacion)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(habitoProgramacion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!HabitoProgramacionExists(habitoProgramacion.IdHabitoProgramacion))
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
            ViewData["IdHabitoLectura"] = new SelectList(_context.HabitoLectura, "IdHabitoLectura", "NombreHabito", habitoProgramacion.IdHabitoLectura);
            return View(habitoProgramacion);
        }

        // GET: HabitoProgramacion/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var habitoProgramacion = await _context.HabitoProgramacion
                .Include(h => h.IdHabitoLecturaNavigation)
                .FirstOrDefaultAsync(m => m.IdHabitoProgramacion == id);
            if (habitoProgramacion == null)
            {
                return NotFound();
            }

            return View(habitoProgramacion);
        }

        // POST: HabitoProgramacion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var habitoProgramacion = await _context.HabitoProgramacion.FindAsync(id);
            if (habitoProgramacion != null)
            {
                _context.HabitoProgramacion.Remove(habitoProgramacion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool HabitoProgramacionExists(long id)
        {
            return _context.HabitoProgramacion.Any(e => e.IdHabitoProgramacion == id);
        }
    }
}
