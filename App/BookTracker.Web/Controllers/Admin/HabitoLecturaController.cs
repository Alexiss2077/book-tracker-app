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
    public class HabitoLecturaController : Controller
    {
        private readonly BookTrackerContext _context;

        public HabitoLecturaController(BookTrackerContext context)
        {
            _context = context;
        }

        // GET: HabitoLectura
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var query = _context.HabitoLectura.Include(h => h.IdUsuarioNavigation);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Min(page, totalPages);

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            var items = await query
                .OrderBy(e => e.IdHabitoLectura)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(items);
        }

        // GET: HabitoLectura/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var habitoLectura = await _context.HabitoLectura
                .Include(h => h.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdHabitoLectura == id);
            if (habitoLectura == null)
            {
                return NotFound();
            }

            return View(habitoLectura);
        }

        // GET: HabitoLectura/Create
        public IActionResult Create()
        {
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario");
            return View();
        }

        // POST: HabitoLectura/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdHabitoLectura,IdUsuario,NombreHabito,MinutosObjetivoDiario,FechaInicio,ActivoHabito,Descripcion")] HabitoLectura habitoLectura)
        {
            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                _context.Add(habitoLectura);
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", habitoLectura.IdUsuario);
            return View(habitoLectura);
        }

        // GET: HabitoLectura/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var habitoLectura = await _context.HabitoLectura.FindAsync(id);
            if (habitoLectura == null)
            {
                return NotFound();
            }
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", habitoLectura.IdUsuario);
            return View(habitoLectura);
        }

        // POST: HabitoLectura/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("IdHabitoLectura,IdUsuario,NombreHabito,MinutosObjetivoDiario,FechaInicio,ActivoHabito,Descripcion")] HabitoLectura habitoLectura)
        {
            if (id != habitoLectura.IdHabitoLectura)
            {
                return NotFound();
            }

            ModelState.Remove("Estatus");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(habitoLectura);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!HabitoLecturaExists(habitoLectura.IdHabitoLectura))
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
            ViewData["IdUsuario"] = new SelectList(_context.Usuario, "IdUsuario", "NombreUsuario", habitoLectura.IdUsuario);
            return View(habitoLectura);
        }

        // GET: HabitoLectura/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var habitoLectura = await _context.HabitoLectura
                .Include(h => h.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdHabitoLectura == id);
            if (habitoLectura == null)
            {
                return NotFound();
            }

            return View(habitoLectura);
        }

        // POST: HabitoLectura/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var habitoLectura = await _context.HabitoLectura.FindAsync(id);
            if (habitoLectura != null)
            {
                _context.HabitoLectura.Remove(habitoLectura);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool HabitoLecturaExists(long id)
        {
            return _context.HabitoLectura.Any(e => e.IdHabitoLectura == id);
        }
    }
}
